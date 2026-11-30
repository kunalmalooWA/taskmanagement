using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagement.DTOs;
using TaskManagement.Extensions;
using TaskManagement.Services;

namespace TaskManagement.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request) =>
        await auth.LoginAsync(request);

    [HttpGet("me")]
    [Authorize]
    public ActionResult<MeResponse> Me() =>
        new MeResponse(User.GetUserId(), User.FindFirstValue(ClaimTypes.Email)!, User.GetRole().ToString());
}