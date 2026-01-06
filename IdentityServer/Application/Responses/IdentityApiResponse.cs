using System.ComponentModel.DataAnnotations;

namespace Application.Responses
{
    public class IdentityApiResponse<T>
    {
        public bool IsSuccess { get; init; }
        public int Status { get; init; }
        public T? Data { get; init; }
        public string Message { get; init; } = string.Empty;
        public Dictionary<string, string[]> Errors { get; init; } = new();

        public static IdentityApiResponse<T> Success(T data, string message = "") =>
            new() { Status = 200, IsSuccess = true, Data = data, Message = message };

        public static IdentityApiResponse<T> Failure(int? status, string message, Dictionary<string, string[]>? errors = null) =>
            new() { Status = status ?? 500, IsSuccess = false, Message = message, Errors = errors ?? new() };
    }

    public class IdentityApiResponse
    {
        public bool IsSuccess { get; init; }
        public int Status { get; init; }
        public string Message { get; init; } = string.Empty;
        public Dictionary<string, string[]> Errors { get; init; } = new();

        public static IdentityApiResponse Success(string message = "") =>
            new() { Status = 200, IsSuccess = true, Message = message };

        public static IdentityApiResponse Failure(int? status, string message, Dictionary<string, string[]>? errors = null) =>
            new() { Status = status ?? 500,  IsSuccess = false, Message = message, Errors = errors ?? new() };
    }

    // ===== Token Response (từ OpenIddict) =====
    public record TokenResponse
    {
        public string AccessToken { get; init; } = string.Empty;
        public string? RefreshToken { get; init; }
        public string TokenType { get; init; } = "Bearer";
        public int ExpiresIn { get; init; }
        public string? Scope { get; init; }
    }

    // ===== User Response =====
    public record UserResponse
    {
        public int Id { get; init; }
        public string Email { get; init; } = string.Empty;
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
        public string FullName { get; init; } = string.Empty;
        public string? PhoneNumber { get; init; } 
        public bool EmailConfirmed { get; init; }
        public bool IsActive { get; init; }
        public bool TwoFactorEnabled { get; init; }
        public string? TimeZone { get; init; }
        public string? PreferredLanguage { get; init; }
        public string? Avatar { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? LastLoginAt { get; init; }
        public string[] Roles { get; init; } = Array.Empty<string>();
    }

    // ===== Role Response =====
    public record RoleResponse
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public string[] Permissions { get; init; } = Array.Empty<string>();
        public bool IsSystemRole { get; init; }
        public DateTime CreatedAt { get; init; }
        public int UserCount { get; init; }
    }

    // ===== Audit Log Response =====
    public record AuditLogResponse
    {
        public long Id { get; init; }
        public int? UserId { get; init; }
        public string? UserEmail { get; init; }
        public string Action { get; init; } = string.Empty;
        public string Resource { get; init; } = string.Empty;
        public string Details { get; init; } = string.Empty;
        public string IpAddress { get; init; } = string.Empty;
        public string UserAgent { get; init; } = string.Empty;
        public string Severity { get; init; } = string.Empty;
        public DateTime Timestamp { get; init; }
        public Dictionary<string, string>? Metadata { get; init; }
    }

    // ===== Paginated Response =====
    public record IdentityPagedResponse<T>
    {
        public List<T> Items { get; init; } = new();
        public int PageNumber { get; init; }
        public int PageSize { get; init; }
        public int TotalPages { get; init; }
        public long TotalCount { get; init; }
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;
    }

    // ===== Statistics Response =====
    public record DashboardStatsResponse
    {
        public int TotalUsers { get; init; }
        public int ActiveUsers { get; init; }
        public int TotalRoles { get; init; }
        public int TodayLogins { get; init; }
        public int FailedLoginsToday { get; init; }
        public List<LoginActivityResponse> RecentActivity { get; init; } = new();
    }

    public record LoginActivityResponse
    {
        public DateTime Timestamp { get; init; }
        public string UserEmail { get; init; } = string.Empty;
        public string Action { get; init; } = string.Empty;
        public string IpAddress { get; init; } = string.Empty;
        public bool Success { get; init; }
    }

    public record UserStatsResponse
    {
        public int TotalLogins { get; init; }
        public DateTime? LastLogin { get; init; }
        public int FailedLoginAttempts { get; init; }
        public int ActiveSessions { get; init; }
        public DateTime? PasswordLastChanged { get; init; }
        public bool TwoFactorEnabled { get; init; }
    }

    public record LoginHistoryResponse
    {
        public DateTime Timestamp { get; init; }
        public string Action { get; init; } = string.Empty;
        public string IpAddress { get; init; } = string.Empty;
        public string DeviceName { get; init; } = string.Empty;
        public bool Success { get; init; }
    }

    public record UserInfo(
        int Id,
        string Email,
        string FirstName,
        string LastName,
        string FullName,
        string[] Roles,
        Dictionary<string, string> Claims,
        DateTime LastLoginAt,
        bool TwoFactorEnabled
    );

    public record SessionResponse
    {
        public int Id { get; init; }
        public string DeviceName { get; init; } = string.Empty;
        public string IpAddress { get; init; } = string.Empty;
        public DateTime CreatedAt { get; init; }
        public DateTime LastAccessedAt { get; init; }
        public DateTime? ExpiresAt { get; init; }
        public bool IsCurrent { get; init; }
        public string Location { get; init; } = "Unknown"; // Optional: Add GeoIP lookup
    }

    public record ApplicationResponse
    {
        public string? Id { get; set; }
        public string? ClientId { get; set; }
        public string? ClientSecret { get; set; } // Chỉ hiển thị khi tạo mới hoặc regenerate
        public string? DisplayName { get; set; }
        public string? ClientType { get; set; }
        public string? ConsentType { get; set; }
        public List<string> RedirectUris { get; set; } = new();
        public List<string> PostLogoutRedirectUris { get; set; } = new();
        public List<string> Permissions { get; set; } = new();
    }

    public record RegenerateSecretResponse
    {
        public string? ClientId { get; set; }
        public string? ClientSecret { get; set; }
        public DateTime RegeneratedAt { get; set; }
        public string? Warning { get; set; }
    }

    public record TokenLifetimeResponse
    {
        public string? ClientId { get; set; }

        [Display(Name = "Access Token Lifetime (seconds)")]
        public int AccessTokenLifetime { get; set; }

        [Display(Name = "Identity Token Lifetime (seconds)")]
        public int IdentityTokenLifetime { get; set; }

        [Display(Name = "Refresh Token Lifetime (seconds)")]
        public int RefreshTokenLifetime { get; set; }

        [Display(Name = "Authorization Code Lifetime (seconds)")]
        public int AuthorizationCodeLifetime { get; set; }

        [Display(Name = "Device Code Lifetime (seconds)")]
        public int DeviceCodeLifetime { get; set; }

        [Display(Name = "Absolute Refresh Token Lifetime (seconds)")]
        public int? AbsoluteRefreshTokenLifetime { get; set; }

        [Display(Name = "Use Sliding Refresh Token")]
        public bool UseRefreshTokenSliding { get; set; }

        [Display(Name = "Allow Remember Me")]
        public bool AllowRememberMe { get; set; }

        [Display(Name = "Remember Me Token Lifetime (seconds)")]
        public int? RememberMeTokenLifetime { get; set; }
    }

    public record MfaTokenData
    {
        public string UserId { get; set; }
        public string ClientId { get; set; }
        public string Scope { get; set; }
    }
}
