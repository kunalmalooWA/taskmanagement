using Microsoft.EntityFrameworkCore;
using TaskManagement.Models;

namespace TaskManagement.Data
{
    public class AppDbContext: DbContext
    {
        public DbSet<ApplicationUser> Users { get; set; }
        public DbSet<Project> Project { get; set; }
        public DbSet<ProjectMember> ProjectMembers { get; set; }
        public DbSet<UserManager> UserManagers { get; set; }
        public DbSet<TaskEntry> TaskEntries { get; set; }
    }
}
