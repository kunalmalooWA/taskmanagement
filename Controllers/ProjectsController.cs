using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.DTOs;
using TaskManagement.Extensions;
using TaskManagement.Services;

namespace TaskManagement.Controllers;

[ApiController]
[Route("api/projects")]
[Authorize]
public class ProjectsController(ProjectService projects) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Manager")]
    public async Task<ActionResult<CreateProjectResponse>> Create(
        CreateProjectRequest request, CancellationToken ct)
    {
        var created = await projects.CreateAsync(User.GetUserId(), request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Manager,SuperAdmin")]
    public Task<ProjectDetailResponse> Get(Guid id, CancellationToken ct) =>
    projects.GetDetailAsync(id, User.GetUserId(), User.GetRole(), ct);

    [HttpPost("{id:guid}/members")]
    [Authorize(Roles = "Manager")]
    public Task<ProjectDetailResponse> AddMembers(Guid id, AddMembersRequest request, CancellationToken ct) =>
    projects.AddMembersAsync(id, User.GetUserId(), request.MemberIds, ct);

    [HttpDelete("{id:guid}/members/{memberId:guid}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid memberId, CancellationToken ct)
    {
        await projects.RemoveMemberAsync(id, User.GetUserId(), memberId, ct);
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<List<CreateProjectResponse>>> GetMine(CancellationToken ct) =>
        await projects.GetMineAsync(User.GetUserId(), User.GetRole(), ct);
}