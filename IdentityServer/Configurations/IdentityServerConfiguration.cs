using Domain.Entities.Identity;
using IdentityServer.Infrastructure.Services;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Configurations
{
    public static class IdentityServerConfiguration
    {
        public static IServiceCollection AddIdentityConfiguration(this IServiceCollection services)
        {
            services.AddIdentity<User, Role>(options =>
            {
                // Password settings
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
                options.Password.RequiredUniqueChars = 1;

                // Lockout settings
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;

                // User settings
                options.User.RequireUniqueEmail = true;
                options.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

                // Sign in settings
                options.SignIn.RequireConfirmedEmail = false; // Set true in production
                options.SignIn.RequireConfirmedPhoneNumber = false;

                // Token settings
                options.Tokens.EmailConfirmationTokenProvider = TokenOptions.DefaultEmailProvider;
                options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultEmailProvider;
            })
            .AddEntityFrameworkStores<IdentityServerDbContext>()
            .AddDefaultTokenProviders()
            .AddPasswordValidator<DynamicPasswordValidator<User>>();

            // THAY THẾ UserManager và SignInManager
            services.AddScoped<UserManager<User>, DynamicUserManager>();
            services.AddScoped<SignInManager<User>, DynamicSignInManager>();

            return services;
        }
    }
}
