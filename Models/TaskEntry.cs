using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Models
{
    public class TaskEntry
    {
        public Guid Id { get; set; }
        public Guid ProjectId { get; set; }
        public Guid CreatedById { get; set; }
        public required string Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set;  }
        public Project? Project { get; set; }

    }
}
