using System.ComponentModel.DataAnnotations;
using TaskManagement.Enums;

namespace TaskManagement.DTOs;


public record CreateInvitationRequest([param: Required, EmailAddress, MaxLength(256)] string Email);
public record InvitationResponse
(
    Guid Id,
    string Email,
    string Role,
    string Status,
    DateTime CreatedAt,
    DateTime ExpiresAt
);

// EmailSent tells the caller if delivery worked. DevToken only in Development.
public record CreateInvitationResponse(InvitationResponse Invitation, bool EmailSent, string? DevToken);

public record AcceptInvitationRequest(
    [param: Required] string Token,
    [param: Required, MaxLength(100)] string FullName,
    [param: Required] string Password
);

public record TokenRequest([param: Required] string Token);
