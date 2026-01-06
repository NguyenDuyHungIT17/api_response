using Application.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Infrastructure.Services
{
    public class DynamicPasswordValidator<TUser> : IPasswordValidator<TUser> where TUser : class
    {
        private readonly IIdentityPolicyService _settingsService;

        public DynamicPasswordValidator(IIdentityPolicyService settingsService)
        {
            _settingsService = settingsService;
        }

        public async Task<IdentityResult> ValidateAsync(UserManager<TUser> manager, TUser user, string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return IdentityResult.Failed(new IdentityError { Description = "Password cannot be empty." });
            }

            // ĐỌC SETTINGS TỪ DB MỖI LẦN VALIDATE
            var settings = await _settingsService.GetSettingsAsync();
            var errors = new List<IdentityError>();

            // Check length
            if (password.Length < settings.PasswordRequiredLength)
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordTooShort",
                    Description = $"Password must be at least {settings.PasswordRequiredLength} characters."
                });
            }

            // Check digit
            if (settings.PasswordRequireDigit && !password.Any(char.IsDigit))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordRequiresDigit",
                    Description = "Password must contain at least one digit (0-9)."
                });
            }

            // Check lowercase
            if (settings.PasswordRequireLowercase && !password.Any(char.IsLower))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordRequiresLower",
                    Description = "Password must contain at least one lowercase letter (a-z)."
                });
            }

            // Check uppercase
            if (settings.PasswordRequireUppercase && !password.Any(char.IsUpper))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordRequiresUpper",
                    Description = "Password must contain at least one uppercase letter (A-Z)."
                });
            }

            // Check non-alphanumeric
            if (settings.PasswordRequireNonAlphanumeric && !password.Any(c => !char.IsLetterOrDigit(c)))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordRequiresNonAlphanumeric",
                    Description = "Password must contain at least one special character (!@#$%^&*...)."
                });
            }

            // Check unique chars
            if (password.Distinct().Count() < settings.PasswordRequiredUniqueChars)
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordRequiresUniqueChars",
                    Description = $"Password must contain at least {settings.PasswordRequiredUniqueChars} unique characters."
                });
            }

            return errors.Count == 0 ? IdentityResult.Success : IdentityResult.Failed(errors.ToArray());
        }
    }
}
