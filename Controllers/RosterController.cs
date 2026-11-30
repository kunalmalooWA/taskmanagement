using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.DTOs;
using TaskManagement.Extensions;
using TaskManagement.Services;

namespace TaskManagement.Controllers
{
    [ApiController]
    [Route("api/roster")]
    [Authorize(Roles = "Manager")]
    public class RosterController(RosterService roster) : ControllerBase
    {
        [HttpGet]
        public Task<List<RosterEmployeeResponse>> List(CancellationToken ct) =>
            roster.ListAsync(User.GetUserId(), ct);
    }
}
