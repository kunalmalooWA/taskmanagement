using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Security.Cryptography;
using System.Text;
using TaskManagement.Data;
using TaskManagement.DTOs;
using TaskManagement.Enums;
using TaskManagement.Exceptions;
using TaskManagement.Models;

namespace TaskManagement.Services
{
    public class InvitationService(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        AccountService accounts,
        IEmailService mailer,
        IConfiguration config,
        ILogger<InvitationService> logger)
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);
        private const string InvalidMsg = "Invitation is invalid or has expired.";
        private static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        // ---------------- create ----------------
        public async Task<(InvitationResponse Invitation, string Token, bool EmailSent)> CreateAsync(Guid senderId, UserRole senderRole, string email, CancellationToken ct)
        {
            var targetRole = senderRole switch
            {
                UserRole.SuperAdmin => UserRole.Manager,
                UserRole.Manager => UserRole.Employee,
                _ => throw new ForbiddenException("You cannot invite users.")
            };

            email = email.Trim().ToLowerInvariant();
            var now = DateTime.UtcNow;
            var duplicate = await db.Invitations.AnyAsync(i =>
                i.SenderId == senderId && i.Email == email &&
                i.Status == InvitationStatus.Pending && i.ExpiresAt > now, ct);
            if (duplicate)
                throw new ConflictException("A pending invitation for this email already exists.");

            if (targetRole == UserRole.Employee)
            {
                var normalized = userManager.NormalizeEmail(email);
                var alreadyOnRoster = await db.EmployeeManagers.AnyAsync(em =>
                    em.ManagerId == senderId && em.IsActive &&
                    em.Employee.NormalizedEmail == normalized, ct);
                if (alreadyOnRoster)
                    throw new ConflictException("This employee is already on your roster.");
            }
            var token = NewToken();
            var invitation = new Invitation
            {
                Id = Guid.CreateVersion7(),
                SenderId = senderId,
                Email = email,
                Role = targetRole,
                Status = InvitationStatus.Pending,
                TokenHash = Hash(token),
                CreatedAt = now,
                ExpiresAt = now.Add(Lifetime)
            };
            db.Invitations.Add(invitation);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Invitation {Id} created for {Email} as {Role}", invitation.Id, email, targetRole);
            var emailSent = await TrySendEmailAsync(invitation, senderId, token, ct);   
            return (ToResponse(invitation), token, emailSent);
        }
        
        // ---------------- list / revoke ----------------
        public async Task<List<InvitationResponse>> ListAsync(Guid userId, UserRole role, CancellationToken ct)
        {
            var query = db.Invitations.AsNoTracking();
            if (role != UserRole.SuperAdmin)
                query = query.Where(i => i.SenderId == userId);

            var items = await query.OrderByDescending(i => i.CreatedAt).ToListAsync(ct);
            return [.. items.Select(ToResponse)];
        }
        public async Task RevokeAsync(Guid id, Guid userId, UserRole role, CancellationToken ct)
        {
            var invitation = await db.Invitations.FirstOrDefaultAsync(i =>
                i.Id == id && (role == UserRole.SuperAdmin || i.SenderId == userId), ct)
                ?? throw new NotFoundException("Invitation not found.");

            if (invitation.Status != InvitationStatus.Pending)
                throw new ConflictException("Only pending invitations can be revoked.");
            
            invitation.Status = InvitationStatus.Revoked;

            await db.SaveChangesAsync(ct);
        }
        
        // ---------------- accept: brand-new user (anonymous) ----------------
        public async Task AcceptAsNewUserAsync(AcceptInvitationRequest req, CancellationToken ct)
        {
            var invitation = await FindUsableAsync(req.Token, ct);

            if (await userManager.FindByEmailAsync(invitation.Email) is not null)
                throw new ConflictException(
                    "An account with this email already exists. Log in and accept the invitation instead."
                );

            var user = await accounts.CreateUserAsync(
                invitation.Email, req.FullName, invitation.Role, req.Password, ct);

            await CompleteAsync(invitation, user.Id, ct);
        }

        // ---------------- accept: existing user (authenticated) ----------------
        public async Task AcceptAsExistingUserAsync(Guid userId, string token, CancellationToken ct)
        {
            var invitation = await FindUsableAsync(token, ct);

            var user = await userManager.FindByIdAsync(userId.ToString())
                ?? throw new UnauthorizedAccessException();

            if (!string.Equals(user.Email, invitation.Email, StringComparison.OrdinalIgnoreCase) || user.Role != invitation.Role)
                throw new NotFoundException(InvalidMsg);

            await CompleteAsync(invitation, user.Id, ct);
        }

        // ---------------- decline (anonymous, token-based) ----------------
        public async Task DeclineAsync(string token, CancellationToken ct)
        {
            var invitation = await FindUsableAsync(token, ct);
            await db.Invitations
                .Where(i => i.Id == invitation.Id && i.Status == InvitationStatus.Pending)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, InvitationStatus.Declined), ct);
        }

        // ---------------- resend ----------------
        public async Task<(InvitationResponse Invitation, string Token, bool EmailSent)> ResendAsync(
            Guid id, Guid userId, UserRole role, CancellationToken ct)
        {
            // Ownership inside the query, same as Revoke: someone else's invite looks like "not found".
            var invitation = await db.Invitations.AsNoTracking().FirstOrDefaultAsync(i =>
                i.Id == id && (role == UserRole.SuperAdmin || i.SenderId == userId), ct)
                ?? throw new NotFoundException("Invitation not found.");

            // An expired invite is still "Pending" in the DB (lazy expiry), so it passes here. That's the point.
            if (invitation.Status != InvitationStatus.Pending)
                throw new ConflictException("Only pending or expired invitations can be resent.");

            // Pointless to resend if the employee is already on this manager's roster.
            if (invitation.Role == UserRole.Employee && invitation.SenderId is Guid managerId)
            {
                var normalized = userManager.NormalizeEmail(invitation.Email);
                var onRoster = await db.EmployeeManagers.AnyAsync(em =>
                    em.ManagerId == managerId && em.IsActive &&
                    em.Employee.NormalizedEmail == normalized, ct);
                if (onRoster)
                    throw new ConflictException("This employee is already on your roster.");
            }

            var token = NewToken();
            var newHash = Hash(token);                      // compute outside the EF expression
            var expiresAt = DateTime.UtcNow.Add(Lifetime);

            // Claim, then act: only succeeds if it is STILL pending (not accepted/revoked a moment ago).
            var updated = await db.Invitations
                .Where(i => i.Id == id && i.Status == InvitationStatus.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(i => i.TokenHash, newHash)
                    .SetProperty(i => i.ExpiresAt, expiresAt), ct);

            if (updated == 0)
                throw new ConflictException("Invitation is no longer pending.");

            // The snapshot is untracked, so this only updates our local copy for the email and response.
            invitation.ExpiresAt = expiresAt;

            logger.LogInformation("Invitation {Id} resent to {Email}", invitation.Id, invitation.Email);

            var emailSent = await TrySendEmailAsync(invitation, invitation.SenderId, token, ct);
            return (ToResponse(invitation), token, emailSent);
        }
        // ---------------- helpers ----------------
        // "Claim, then act": atomically flip Pending -> Accepted, then create/reactivate the roster row.
        private async Task CompleteAsync(Invitation invitation, Guid userId, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var claimed = await db.Invitations
            .Where(i => i.Id == invitation.Id && i.Status == InvitationStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.Status, InvitationStatus.Accepted)
                .SetProperty(i => i.AcceptedAt, now), ct);
            
            if (claimed == 0)  // someone else accepted/revoked it a moment ago
                throw new NotFoundException(InvalidMsg);
            if (invitation.Role == UserRole.Employee && invitation.SenderId is Guid managerId)
            {
                var link = await db.EmployeeManagers.FindAsync([managerId, userId], ct);
                if (link is null)
                {
                    db.EmployeeManagers.Add(new EmployeeManager
                    {
                        ManagerId = managerId,
                        EmployeeId = userId,
                        IsActive = true,
                        CreatedAt = now
                    });
                }
                else // re-invite: flip the soft-deleted row back on
                {
                    link.IsActive = true;
                    link.RemovedAt = null;
                    link.RemovedById = null;
                }
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
        }
        private async Task<Invitation> FindUsableAsync(string token, CancellationToken ct)
        {
            var hash = Hash(token.Trim());
            var invitation = await db.Invitations.AsNoTracking()
            .FirstOrDefaultAsync(i => i.TokenHash == hash, ct);
            if (invitation is null
                || invitation.Status != InvitationStatus.Pending
                || invitation.ExpiresAt <= DateTime.UtcNow)
                throw new NotFoundException(InvalidMsg);
            return invitation;
        }
        private static InvitationResponse ToResponse(Invitation i)
        {
            // Lazy expiry: no background job, status is computed on read.
            var status = i.Status == InvitationStatus.Pending && i.ExpiresAt <= DateTime.UtcNow
                ? InvitationStatus.Expired
                : i.Status;
            return new InvitationResponse(i.Id, i.Email, i.Role.ToString(), status.ToString(), i.CreatedAt, i.ExpiresAt);
        }
        private async Task<bool> TrySendEmailAsync(
        Invitation invitation, Guid? senderId, string token, CancellationToken ct)
        {
            try
            {
                var senderName = senderId is Guid sid
                ? await db.Users.AsNoTracking()
                    .Where(u => u.Id == sid)
                    .Select(u => u.FullName)
                    .FirstAsync(ct)
                : "Task Management";

                var baseUrl = config["App:FrontendBaseUrl"]
                    ?? throw new InvalidOperationException("App:FrontendBaseUrl is not configured.");
                var link = $"{baseUrl.TrimEnd('/')}/accept-invite?token={Uri.EscapeDataString(token)}";

                // HtmlEncode user-supplied text so a name like "<script>" can't inject HTML into the email.
                var html = $"""
                <p>Hi,</p>
                <p><b>{WebUtility.HtmlEncode(senderName)}</b> invited you to join Task Management as <b>{invitation.Role}</b>.</p>
                <p><a href="{link}">Accept invitation</a></p>
                <p>This link expires on {invitation.ExpiresAt:dd MMM yyyy} (UTC). If you weren't expecting this, ignore this email.</p>
                """;

                await mailer.SendAsync(invitation.Email, "You've been invited to Task Management", html, ct);
                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The invitation is already saved. Don't fail the request, but tell the caller.
                logger.LogError(ex, "Failed to send invitation email for {InvitationId}", invitation.Id);
                return false;
            }
        }
    }
}
