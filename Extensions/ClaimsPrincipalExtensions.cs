using System.Security.Claims;
using TaskManagement.Enums;

namespace TaskManagement.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static Guid GetUserId(this ClaimsPrincipal user) =>
            Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : throw new UnauthorizedAccessException("Missing or invalid user id claim.");

        public static UserRole GetRole(this ClaimsPrincipal user) =>
            Enum.TryParse<UserRole>(user.FindFirstValue(ClaimTypes.Role), out var role)
                ? role
                : throw new UnauthorizedAccessException("Missing or invalid user role claim.");
    }
}