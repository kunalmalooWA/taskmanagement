using TaskManagement.Enums;

namespace TaskManagement.Models
{
    public class ApplicationUser
    {
        public required string Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public required string Email { get; set; }
        public UserRole Role { get; set; }
    }
}
