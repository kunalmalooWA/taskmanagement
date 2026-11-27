using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Models
{
    public class Project
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public bool IsPersonalProject { get; set; }
        public Guid OwnerId { get; set; }
        public ApplicationUser? Owner { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<TaskEntry>? Tasks { get; set; }
    }
}
