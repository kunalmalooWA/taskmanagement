namespace TaskManagement.Models
{
    public class TaskEntry
    {
        public Guid Id { get; set; }
        public Guid ProjectId { get; set; }
        public Guid CreatedById { get; set; }
        public Guid? DeletedById { get; set; }
        public uint Version { get; set; }
        public ApplicationUser? CreatedBy { get; set; }
        public ApplicationUser? DeletedBy { get; set; }
        public required string Description { get; set; }
        public Project? Project { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }
        public DateTime UpdatedAt { get; set;  }

    }
}
