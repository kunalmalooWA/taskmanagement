using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using TaskManagement.Enums;

namespace TaskManagement.Models
{
    public class ApplicationUser : IdentityUser<Guid>
    {
        public string FullName { get; set; } = string.Empty;
        public UserRole Role { get; set; }
    }
}
