 

using Application.Requests;
using Application.Responses;

namespace Application.interfaces
{
    public interface IUserService
    {
        // Authentication
        Task<IdentityApiResponse<TokenResponse>> LoginAsync(LoginRequest request, string? ipAddress, string? userAgent);
        Task<IdentityApiResponse> RegisterAsync(RegisterRequest request);
        Task<IdentityApiResponse> LogoutAsync(int userId, string? refreshToken = null);
        Task<IdentityApiResponse> LogoutAllDevicesAsync(int userId);

        // Email Confirmation
        Task<IdentityApiResponse> SendEmailConfirmationAsync(string email);
        Task<IdentityApiResponse> ConfirmEmailAsync(ConfirmEmailRequest request);
        Task<IdentityApiResponse> ResendEmailConfirmationAsync(string email);

        // Password Management
        Task<IdentityApiResponse> ChangePasswordAsync(int userId, ChangePasswordRequest request);
        Task<IdentityApiResponse> ForgotPasswordAsync(ForgotPasswordRequest request);
        Task<IdentityApiResponse> ResetPasswordAsync(ResetPasswordRequest request);
        Task<IdentityApiResponse> ValidateResetTokenAsync(string email, string token);

        // Profile Management
        Task<IdentityApiResponse<UserResponse>> GetUserProfileAsync(int userId);
        Task<IdentityApiResponse> UpdateUserProfileAsync(int userId, UpdateProfileRequest request);
        Task<IdentityApiResponse> UpdateAvatarAsync(int userId, string avatarUrl);
        Task<IdentityApiResponse> DeleteAccountAsync(int userId, string password);

        // User Management (Admin)
        Task<IdentityApiResponse<UserResponse>> GetUserByIdAsync(string userId);
        Task<IdentityApiResponse<UserResponse>> GetUserByEmailAsync(string email);
        Task<IdentityApiResponse<IdentityPagedResponse<UserResponse>>> GetUsersAsync(UserFilterRequest filter);
        Task<IdentityApiResponse<UserResponse>> CreateUserAsync(CreateUserRequest request, int? createdBy = null);
        Task<IdentityApiResponse<UserResponse>> UpdateUserAsync(int userId, UpdateUserRequest request, int? updatedBy = null);
        Task<IdentityApiResponse> DeleteUserAsync(int userId, int? deletedBy = null);
        Task<IdentityApiResponse> ActivateUserAsync(int userId);
        Task<IdentityApiResponse> DeactivateUserAsync(int userId);

        // Role Assignment
        Task<IdentityApiResponse> AssignRoleAsync(int userId, string roleName, int? assignedBy = null);
        Task<IdentityApiResponse> RemoveRoleAsync(int userId, string roleName, int? removedBy = null);
        Task<IdentityApiResponse> AssignRolesAsync(int userId, string[] roleNames, int? assignedBy = null);
        Task<IdentityApiResponse<string[]>> GetUserRolesAsync(int userId);

        // Claims Management
        Task<IdentityApiResponse> AddClaimAsync(int userId, string claimType, string claimValue);
        Task<IdentityApiResponse> RemoveClaimAsync(int userId, string claimType, string claimValue);
        Task<IdentityApiResponse<Dictionary<string, string>>> GetUserClaimsAsync(int userId);

        // Two-Factor Authentication
        Task<IdentityApiResponse<string>> EnableTwoFactorAsync(int userId);
        Task<IdentityApiResponse> DisableTwoFactorAsync(int userId, string code);
        Task<IdentityApiResponse> VerifyTwoFactorCodeAsync(int userId, string code);

        // Statistics
        Task<IdentityApiResponse<UserStatsResponse>> GetUserStatsAsync(int userId);
        Task<IdentityApiResponse<List<LoginHistoryResponse>>> GetLoginHistoryAsync(int userId, int limit = 10);
    }
}
