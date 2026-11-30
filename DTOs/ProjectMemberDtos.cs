using System.ComponentModel.DataAnnotations;

namespace TaskManagement.DTOs;

public class ProjectMemberRequest
{
    [Required]
    public Guid ProjectId { get; set; }

    [Required]
    public Guid MemberId { get; set; }
}

public class ProjectMemberResponse
{
    public Guid ProjectId { get; set; }
    public Guid MemberId { get; set; }
    public bool IsActive { get; set; }
    public DateTime AddedAt { get; set; }
}

