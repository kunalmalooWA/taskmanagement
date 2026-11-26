using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;

namespace TaskManagement.Models
{
    public class Invitation
    {
        public required string Id { get; set; }
        public required string SenderId { get; set; }
        public required string TokenHash { get; set; }
        public required string EmailId { get; set; }
        public required string Status { get; set; }
        public required string Role { get; set; }
    }
}
