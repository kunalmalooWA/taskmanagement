using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Dtos;

// No CreatedById: it always comes from the JWT.
public record CreateTaskRequest(
    Guid ProjectId,
    [param: Required, MaxLength(1000)] string Description);

// Version = the xmin value the client received. Sent back to detect stale edits.
public record UpdateTaskRequest(
    [param: Required, MaxLength(1000)] string Description,
    uint Version);

public record TaskResponse(
    Guid Id, Guid ProjectId, string ProjectName,
    Guid CreatedById, string CreatedByName,
    string Description, DateTime CreatedAt, DateTime UpdatedAt, uint Version);