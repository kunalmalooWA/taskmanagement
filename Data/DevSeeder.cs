using Microsoft.AspNetCore.Identity;
using TaskManagement.Enums;
using TaskManagement.Models;
using TaskManagement.Services;

namespace TaskManagement.Data
{
    public static class DevSeeder
    {
        public static async Task SeedAsync(IServiceProvider sp)
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var email = config["Seed:AdminEmail"];
            var password = config["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
            var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
            if (await users.FindByEmailAsync(email) is not null) return;
            await sp.GetRequiredService<AccountService>()
                .CreateUserAsync(email, "Super Admin", UserRole.SuperAdmin, password);
        }
    }
}
