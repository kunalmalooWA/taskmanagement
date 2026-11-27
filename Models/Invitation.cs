using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;
using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Models
{
    public class Invitation
    {
        public Guid Id { get; set; }
        public Guid SenderId { get; set; }
        public ApplicationUser? Sender { get; set; }
        public required string TokenHash { get; set; }
        public required string EmailId { get; set; }
        public required string Status { get; set; }
        public required string Role { get; set; }
    }
}
