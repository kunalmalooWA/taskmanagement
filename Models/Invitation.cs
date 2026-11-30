using TaskManagement.Enums;

namespace TaskManagement.Models
{
    public class Invitation
    {
        public Guid Id { get; set; }
        public Guid? SenderId { get; set; } // null = system
        public required string Email { get; set; }
        public required string TokenHash { get; set; }
        public InvitationStatus Status { get; set; }
        public UserRole Role { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? AcceptedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public ApplicationUser? Sender { get; set; }
    }
}
