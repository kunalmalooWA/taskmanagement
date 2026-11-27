namespace TaskManagement.Models
{
    public class EmployeeManager
    {
        public Guid ManagerId { get; set; }
        public  Guid EmployeeId { get; set; }
        public ApplicationUser? Manager { get; set; }
        public ApplicationUser? Employee { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
    }
}
