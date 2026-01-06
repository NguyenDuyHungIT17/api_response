using Microsoft.AspNetCore.Identity;

namespace Domain.Entities.Identity
{
    public class User : IdentityUser<int>
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string FullName => $"{FirstName} {LastName}".Trim();
        public DateTime? BirthDate { get; set; }
        public string? Gender { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }
        public bool IsActive { get; set; } = true;
        public string? Avatar { get; set; }
        public string? TimeZone { get; set; } = "UTC";
        public string? PreferredLanguage { get; set; } = "en-US";
        public bool TwoFactorRequired { get; set; } = false;
        public DateTime? PasswordChangedAt { get; set; }
        public int FailedLoginAttempts { get; set; } = 0;
        public DateTime? LastFailedLoginAt { get; set; }
        public bool IsUsingDefaultPassword { get; set; } = true;

        // Navigation properties
        public virtual ICollection<UserRole> UserRoles { get; set; } = [];
        public virtual ICollection<UserClaim> UserClaims { get; set; } = [];
        public virtual ICollection<UserLogin> UserLogins { get; set; } = [];
        public virtual ICollection<UserSession> UserSessions { get; set; } = [];
        public virtual ICollection<UserToken> UserTokens { get; set; } = [];
    }
}
