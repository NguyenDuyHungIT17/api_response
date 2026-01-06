namespace Domain.Entities.Identity
{
    public class IdentityPolicy
    {
        public int Id { get; set; }

        // Password
        public bool PasswordRequireDigit { get; set; } = true;
        public bool PasswordRequireUppercase { get; set; } = true;
        public bool PasswordRequireLowercase { get; set; } = true;
        public bool PasswordRequireNonAlphanumeric { get; set; } = true;
        public int PasswordRequiredLength { get; set; } = 8;
        public int PasswordRequiredUniqueChars { get; set; } = 1;

        // Lockout
        public int LockoutDefaultLockoutMinutes { get; set; } = 15;
        public int LockoutMaxFailedAccessAttempts { get; set; } = 5;
        public bool LockoutAllowedForNewUsers { get; set; } = true;

        // User
        public bool UserRequireUniqueEmail { get; set; } = true;

        // SignIn
        public bool SignInRequireConfirmedEmail { get; set; } = true;
        public bool SignInRequireConfirmedPhoneNumber { get; set; } = true;

        // Default Password Settings
        public string DefaultPasswordFixedValue { get; set; } = "User@2025";
        public bool RequirePasswordChangeOnFirstLogin { get; set; } = true;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public string UpdatedBy { get; set; }
    }
}
