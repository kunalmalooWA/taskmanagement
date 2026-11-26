namespace TaskManagement.Models
{
    public class Project
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string OwmerId { get; set; }
        public ApplicationUser Owner { get; set; }
        public required DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
