using System.ComponentModel.DataAnnotations;

namespace TaskManagement.DTOs;

public record CreateProjectRequest(
    [param: Required, MaxLength(200)] string Name,
    Guid[]? MemberIds = null); // optional initial members, must be on the roster

public record CreateProjectResponse
(
    Guid Id,
    string Name,
    bool IsPersonalProject
);

public record AddMembersRequest([param: Required, MinLength(1)] Guid[] MemberIds);

public record MemberResponse(Guid UserId, string FullName, string Email, bool IsActive, DateTime AddedAt);

public record ProjectDetailResponse(
    Guid Id, string Name, bool IsPersonalProject, List<MemberResponse> Members);

public record RosterEmployeeResponse(Guid Id, string FullName, string Email);