namespace TaskManagement.Models
{
    public class UserManager
    {
        public required string ManagerId { get; set; }
        public  required string EmployeeId { get; set; }
        public required ApplicationUser Manager { get; set; }
        public required ApplicationUser Employee { get; set; }
    }
}
