using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.DTOs;
using TaskManagement.Extensions;
using TaskManagement.Models;
using TaskManagement.Services;

namespace TaskManagement.Controllers
{
    [ApiController]
    [Route("api/invitations")]
    public class InvitationsController(InvitationService invitations, IHostEnvironment env) : ControllerBase
    {
        [HttpPost]
        [Authorize(Roles = "SuperAdmin,Manager")]
        public async Task<ActionResult<CreateInvitationResponse>> Create(CreateInvitationRequest request, CancellationToken ct)
        {
            var (invitation, token, emailSent) = await invitations.CreateAsync(User.GetUserId(), User.GetRole(), request.Email, ct);
            var body = new CreateInvitationResponse(invitation, emailSent, env.IsDevelopment() ? token : null);
            return StatusCode(StatusCodes.Status201Created, body);
        }
        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Manager")]
        public async Task<ActionResult<List<InvitationResponse>>> List(CancellationToken ct) =>
            await invitations.ListAsync(User.GetUserId(), User.GetRole(), ct);

        [HttpPost("{id:guid}/revoke")]
        [Authorize(Roles = "SuperAdmin,Manager")]
        public async Task<IActionResult> Revoke(Guid id, CancellationToken ct)
        {
            await invitations.RevokeAsync(id, User.GetUserId(), User.GetRole(), ct);
            return NoContent();
        }
        [HttpPost("accept")]
        [AllowAnonymous]
        public async Task<IActionResult> Accept(AcceptInvitationRequest request, CancellationToken ct)
        {
            await invitations.AcceptAsNewUserAsync(request, ct);
            return NoContent();   // client now calls /api/auth/login
        }
        [HttpPost("accept-existing")]
        [Authorize]
        public async Task<IActionResult> AcceptExisting(TokenRequest request, CancellationToken ct)
        {
            await invitations.AcceptAsExistingUserAsync(User.GetUserId(), request.Token, ct);
            return NoContent();
        }
        [HttpPost("decline")]
        [AllowAnonymous]
        public async Task<IActionResult> Decline(TokenRequest request, CancellationToken ct)
        {
            await invitations.DeclineAsync(request.Token, ct);
            return NoContent();
        }
        [HttpPost("{id:guid}/resend")]
        [Authorize(Roles = "SuperAdmin,Manager")]
        public async Task<ActionResult<CreateInvitationResponse>> Resend(Guid id, CancellationToken ct)
        {
            var (invitation, token, emailSent) = await invitations.ResendAsync(
                id, User.GetUserId(), User.GetRole(), ct);

            // Same response shape as Create. DevToken only in Development.
            return new CreateInvitationResponse(invitation, emailSent, env.IsDevelopment() ? token : null);
        }
    }
}
