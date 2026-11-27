namespace TaskManagement.Models
{
    public class ProjectMember
    {
        public Guid ProjectId { get; set; }
        public Guid MemberId { get; set; }
        public Project? Project { get; set; }
        public ApplicationUser? Member { get; set; }
    }
}
