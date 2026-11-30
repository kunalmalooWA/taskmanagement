using Microsoft.AspNetCore.Identity;
using TaskManagement.DTOs;
using TaskManagement.Models;

namespace TaskManagement.Services;

public class AuthService(UserManager<ApplicationUser> users, TokenService tokens)
{
    private const string Invalid = "Invalid email or password.";

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email)
                   ?? throw new UnauthorizedAccessException(Invalid);

        if (await users.IsLockedOutAsync(user))
            throw new UnauthorizedAccessException(Invalid);

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);   // counts toward lockout
            throw new UnauthorizedAccessException(Invalid);
        }

        await users.ResetAccessFailedCountAsync(user);

        var (token, expires) = tokens.Create(user);
        return new LoginResponse(token, expires, user.Role.ToString(), user.FullName);
    }
}