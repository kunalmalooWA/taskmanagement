namespace TaskManagement.Models
{
    public class EmployeeManager
    {
        public Guid ManagerId { get; set; }
        public  Guid EmployeeId { get; set; }
        public bool IsActive { get; set; }
        public DateTime? RemovedAt { get; set; }
        public Guid? RemovedById { get; set; }
        public DateTime CreatedAt { get; set; }
        public ApplicationUser? Employee { get; set; }
        public ApplicationUser? Manager { get; set; }
        public ApplicationUser? RemovedBy { get; set; }
    }
}
