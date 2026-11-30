using System.ComponentModel.DataAnnotations;

namespace TaskManagement.DTOs;

public record LoginRequest
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; init; } = string.Empty;
    [Required, StringLength(128)] public string Password { get; init; } = string.Empty;
}

public record LoginResponse(string AccessToken, DateTime ExpiresAt, string Role, string FullName);
public record MeResponse(Guid Id, string Email, string Role);