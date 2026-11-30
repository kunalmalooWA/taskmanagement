using System.ComponentModel.DataAnnotations;

namespace TaskManagement.DTOs;

public class EmployeeManagerRequest
{
    [Required]
    public Guid ManagerId { get; set; }

    [Required]
    public Guid EmployeeId { get; set; }
}

public class EmployeeManagerResponse
{
    public Guid ManagerId { get; set; }
    public Guid EmployeeId { get; set; }
    public bool IsActive { get; set; }
    public DateTime? RemovedAt { get; set; }
    public Guid? RemovedById { get; set; }
    public DateTime CreatedAt { get; set; }
}
