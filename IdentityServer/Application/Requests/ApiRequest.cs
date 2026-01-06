using System.ComponentModel.DataAnnotations;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Application.Requests
{
    // ===== Authentication Requests =====
    public record LoginRequest
    {
        [Required(ErrorMessage = "UserName is required")]
        public string UserName { get; init; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        public string Password { get; init; } = string.Empty;

        public bool RememberMe { get; init; } = false;
        public string? ReturnUrl { get; init; }  = null;
    }

    public record RegisterRequest
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&#])[A-Za-z\d@$!%*?&#]{8,}$",
            ErrorMessage = "Password must contain uppercase, lowercase, number and special character")]
        public string Password { get; init; } = string.Empty;

        [Required(ErrorMessage = "First name is required")]
        [MaxLength(100)]
        public string FirstName { get; init; } = string.Empty;

        [Required(ErrorMessage = "Last name is required")]
        [MaxLength(100)]
        public string LastName { get; init; } = string.Empty;

        [MaxLength(100)]
        public string? TimeZone { get; init; } = "UTC";

        [MaxLength(10)]
        public string? PreferredLanguage { get; init; } = "en-US";
    }

    public record RefreshTokenRequest
    {
        [Required(ErrorMessage = "Refresh token is required")]
        public string RefreshToken { get; init; } = string.Empty;
    }

    public record RevokeTokenRequest
    {
        [Required(ErrorMessage = "Token is required")]
        public string Token { get; init; } = string.Empty;

        public string? TokenTypeHint { get; init; } // "access_token" or "refresh_token"
    }

    // ===== User Management Requests =====
    public record ChangePasswordRequest
    {
        [Required(ErrorMessage = "Current password is required")]
        public string CurrentPassword { get; init; } = string.Empty;

        [Required(ErrorMessage = "New password is required")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
        public string NewPassword { get; init; } = string.Empty;

        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
        public string ConfirmNewPassword { get; init; } = string.Empty;
    }

    public record UpdateProfileRequest
    {
        [Required]
        [MaxLength(100)]
        public string FirstName { get; init; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string LastName { get; init; } = string.Empty;

        [MaxLength(100)]
        public string? TimeZone { get; init; }

        [MaxLength(10)]
        public string? PreferredLanguage { get; init; }

        [MaxLength(500)]
        public string? Avatar { get; init; }
    }

    public record ForgotPasswordRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; init; } = string.Empty;
    }

    public record ResetPasswordRequest
    {
        [Required]
        public int UserId { get; set; }
    }

    public record ConfirmEmailRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; init; } = string.Empty;

        [Required]
        public string Token { get; init; } = string.Empty;
    }

    // ===== Admin Requests =====
    public record CreateUserRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; init; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; init; } = string.Empty;

        [Required]
        public string FirstName { get; init; } = string.Empty;

        [Required]
        public string LastName { get; init; } = string.Empty;

        public string[] Roles { get; init; } = Array.Empty<string>();

        public bool EmailConfirmed { get; init; } = false;

        public bool TwoFactorRequired { get; init; } = false;

        public string? PhoneNumber { get; set; }
    }

    public record UpdateUserRequest
    {
        [Required]

        public string FirstName { get; init; } = string.Empty;

        [Required]
        public string LastName { get; init; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public bool IsActive { get; init; } = true;

        public bool TwoFactorRequired { get; init; } = false;

        public string[] Roles { get; init; } = Array.Empty<string>();
    }

    public record CreateRoleRequest
    {
        [Required]
        [MaxLength(256)]
        public string Name { get; init; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; init; }

        public string[] Permissions { get; init; } = Array.Empty<string>();
    }

    public record UpdateRoleRequest
    {
        [Required]
        [MaxLength(256)]
        public string Name { get; init; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; init; }

        public string[] Permissions { get; init; } = Array.Empty<string>();
    }

    public record UserFilterRequest
    {
        public int Page { get; init; } = 0;
        public int PageSize { get; init; } = 0;
        public string? Search { get; init; }
        public bool? IsActive { get; init; }
        public string? Role { get; init; }
        public DateTime? CreatedFrom { get; init; }
        public DateTime? CreatedTo { get; init; }
        public string? SortBy { get; init; } = "CreatedAt";
        public bool SortDescending { get; init; } = true;
    }

    public record ConsentRequest(
        string ApplicationName,
        string[] RequestedScopes,
        string[] GrantedScopes,
        bool RememberConsent = false
    );
    public record AssignRoleRequest
    {
        [Required]
        public int UserId { get; set; }

        [Required]
        public List<string> Roles { get; set; } = new();
    }

    public record CreateApplicationRequest
    {
        [Required(ErrorMessage = "ClientId là bắt buộc")]
        [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "ClientId chỉ được chứa chữ, số, dấu chấm, gạch dưới và gạch ngang")]
        public string ClientId { get; set; } = string.Empty;

        public string? DisplayName { get; set; }

        [Required(ErrorMessage = "ClientType là bắt buộc")]
        public string ClientType { get; set; } = ClientTypes.Public; // public, confidential

        public string? ConsentType { get; set; } = ConsentTypes.Explicit; // explicit, implicit, external, systematic

        public List<string>? RedirectUris { get; set; }
        public List<string>? PostLogoutRedirectUris { get; set; }

        // Flow permissions
        public bool AllowAuthorizationCodeFlow { get; set; } = true;
        public bool AllowClientCredentials { get; set; } = false;
        public bool AllowRefreshToken { get; set; } = true;
        public bool AllowPassword { get; set; } = false;
        public bool AllowImplicit { get; set; } = false;
        public bool AllowDeviceCode { get; set; } = false;

        // Endpoint permissions
        public bool AllowTokenEndpoint { get; set; } = true;
        public bool AllowIntrospection { get; set; } = false;
        public bool AllowRevocation { get; set; } = true;
        public bool AllowLogout { get; set; } = true;

        // Scopes
        public List<string>? Scopes { get; set; }
    }

    public record UpdateApplicationRequest
    {
        public string? DisplayName { get; set; }
        public string? ClientType { get; set; }
        public string? ConsentType { get; set; }
        public List<string>? RedirectUris { get; set; }
        public List<string>? PostLogoutRedirectUris { get; set; }
        public List<string>? Permissions { get; set; }
    }

    public record UpdateTokenLifetimeRequest
    {
        [Range(60, 86400, ErrorMessage = "Access token lifetime phải từ 60s - 24h")]
        public int AccessTokenLifetime { get; set; } = 3600;

        [Range(60, 86400, ErrorMessage = "Identity token lifetime phải từ 60s - 24h")]
        public int IdentityTokenLifetime { get; set; } = 3600;

        [Range(3600, 31536000, ErrorMessage = "Refresh token lifetime phải từ 1h - 1 năm")]
        public int RefreshTokenLifetime { get; set; } = 2592000;

        [Range(60, 3600, ErrorMessage = "Authorization code lifetime phải từ 60s - 1h")]
        public int AuthorizationCodeLifetime { get; set; } = 600;

        [Range(60, 3600, ErrorMessage = "Device code lifetime phải từ 60s - 1h")]
        public int DeviceCodeLifetime { get; set; } = 300;

        public int? AbsoluteRefreshTokenLifetime { get; set; }

        public bool UseRefreshTokenSliding { get; set; } = true;

        public bool AllowRememberMe { get; set; } = true;

        public int? RememberMeTokenLifetime { get; set; }
    }

    public record AddIpRuleRequest
    {
        public string? ClientId { get; set; }
        public string IpAddress { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public record CheckIpRequest
    {
        public string IpAddress { get; set; } = string.Empty;
        public string? ClientId { get; set; }
    }
}
