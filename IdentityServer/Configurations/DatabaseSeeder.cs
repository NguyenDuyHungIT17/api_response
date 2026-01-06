using Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Configurations
{
    public class DatabaseSeeder : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;

        public DatabaseSeeder(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

            // Check nếu admin đã tồn tại
            var admin = await userManager.FindByEmailAsync("admin@system.local");
            if (admin == null)
            {
                var adminUser = new User
                {
                    UserName = "admin@system.local",
                    NormalizedUserName = "ADMIN@SYSTEM.LOCAL",
                    Email = "admin@system.local",
                    NormalizedEmail = "ADMIN@SYSTEM.LOCAL",
                    EmailConfirmed = true,
                    FirstName = "System",
                    LastName = "Administrator",
                    SecurityStamp = "2",
                    ConcurrencyStamp = "2",
                    IsActive = true,
                    TwoFactorRequired = false,
                    CreatedAt = new DateTime(2025, 01, 01, 0, 0, 0, DateTimeKind.Utc),
                    PasswordHash = "AQAAAAIAAYagAAAAEJbkm9Q34C+NKhivQ5hszE8r0t3j7x4YnYvZTvyGyjF0qMUk20HT8FeqRQGe6aVY6Q=="
                };

                // UserManager tự động hash password
                await userManager.CreateAsync(adminUser, "Admin@123456!");
                await userManager.AddToRoleAsync(adminUser, "Administrator");
            }
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }   
}
