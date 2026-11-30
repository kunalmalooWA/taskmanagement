using Microsoft.AspNetCore.Identity;
using TaskManagement.Data;
using TaskManagement.Enums;
using TaskManagement.Exceptions;
using TaskManagement.Models;

namespace TaskManagement.Services;

public class AccountService(UserManager<ApplicationUser> users, AppDbContext db)
{
    public async Task<ApplicationUser> CreateUserAsync(
        string email, string fullName, UserRole role, string password, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,   // the invite proved ownership of the mailbox
            FullName = fullName,
            Role = role
        };

        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new ConflictException(string.Join(" ", result.Errors.Select(e => e.Description)));

        var now = DateTime.UtcNow;
        db.Projects.Add(new Project
        {
            Id = Guid.CreateVersion7(),
            Name = $"{fullName} (personal)",
            OwnerId = user.Id,
            IsPersonalProject = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        await db.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);   // account and personal project exist together, or neither does
        return user;
    }
}