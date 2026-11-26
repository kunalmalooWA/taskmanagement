namespace TaskManagement.Models
{
    public class TaskEntry
    {
        public required string Id { get; set; }
        public required string ProjectId { get; set; }
        public required Project Project { get; set; }
        public required string Description { get; set; }
        public required string CreatedById { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set;  }

    }
}
