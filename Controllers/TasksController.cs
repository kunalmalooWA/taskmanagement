using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Dtos;
using TaskManagement.Extensions;
using TaskManagement.Services;
using static Microsoft.Data.SqlClient.Internal.SqlClientEventSource;

namespace TaskManagement.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize]
public class TasksController(TaskService tasks) : ControllerBase
{
    // Everyone logged in; the service decides WHAT they see.
    [HttpGet]
    public Task<List<TaskResponse>> List(CancellationToken ct) =>
        tasks.ListAsync(User.GetUserId(), User.GetRole(), ct);

    [HttpPost]
    [Authorize(Roles = "Employee")]
    public async Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request, CancellationToken ct)
    {
        var created = await tasks.CreateAsync(User.GetUserId(), request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Employee")]
    public Task<TaskResponse> Update(Guid id, UpdateTaskRequest request, CancellationToken ct) =>
        tasks.UpdateAsync(id, User.GetUserId(), request, ct);

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] uint version)
    {
        await tasks.DeleteAsync(id, User.GetUserId(), User.GetRole(), version);
        return NoContent();
    }
}