namespace TaskManagement.Models
{
    public class ProjectMember
    {
        public required int ProjectId { get; set; }
        public required int UserId { get; set; }
        public required Project Project { get; set; }
        public required ApplicationUser User { get; set; }
    }
}
