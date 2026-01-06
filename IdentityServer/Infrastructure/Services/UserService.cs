using Application.interfaces;
using Application.Mapping;
using Application.Requests;
using Application.Responses;
using Domain.Entities.Identity;
using IdentityServer.Application.Interfaces;
using IdentityServer.Infrastructure.Helper;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using System.Data;
using System.Security.Claims;

namespace Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly RoleManager<Role> _roleManager;
        private readonly IdentityServerDbContext _context;
        private readonly IAuditService _auditService;
        private readonly ISessionService _sessionService;
        private readonly ILogger<UserService> _logger;
        private readonly IDefaultPasswordService _defaultPasswordService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IEmailService _emailService;

        public UserService(UserManager<User> userManager, SignInManager<User> signInManager, RoleManager<Role> roleManager, IdentityServerDbContext context, IAuditService auditService
            , ISessionService sessionService, ILogger<UserService> logger, 
            IDefaultPasswordService defaultPasswordService, IHttpContextAccessor httpContextAccessor,
            IEmailService emailService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _context = context;
            _auditService = auditService;
            _sessionService = sessionService;
            _logger = logger;
            _defaultPasswordService = defaultPasswordService;
            _httpContextAccessor = httpContextAccessor;
            _emailService = emailService;
        }

        public async Task<IdentityApiResponse> ActivateUserAsync(int userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                user.IsActive = true;
                await _userManager.UpdateAsync(user);

                await _auditService.LogAsync(null, "USER_ACTIVATED", "Admin", $"Activated user: {user.Email}");
                return IdentityApiResponse.Success("User activated successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error activating user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> AddClaimAsync(int userId, string claimType, string claimValue)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                var claim = new Claim(claimType, claimValue);
                var result = await _userManager.AddClaimAsync(user, claim);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Failed to add claim", errors);
                }

                await _auditService.LogAsync(null, "CLAIM_ADDED", "Admin",
                    $"Added claim {claimType}={claimValue} to user {user.Email}");

                return IdentityApiResponse.Success("Claim added successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding claim to user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> AssignRoleAsync(int userId, string roleName, int? assignedBy = null)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                var roleExists = await _roleManager.RoleExistsAsync(roleName);
                if (!roleExists)
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, $"Role '{roleName}' does not exist");

                var isInRole = await _userManager.IsInRoleAsync(user, roleName);
                if (isInRole)
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, $"User already has role '{roleName}'");

                var result = await _userManager.AddToRoleAsync(user, roleName);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Failed to assign role", errors);
                }

                await _auditService.LogAsync(assignedBy, "ROLE_ASSIGNED", "Admin",
                    $"Assigned role '{roleName}' to user {user.Email}");

                return IdentityApiResponse.Success($"Role '{roleName}' assigned successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning role to user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> AssignRolesAsync(int userId, string[] roleNames, int? assignedBy = null)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                // Validate all roles exist
                foreach (var roleName in roleNames)
                {
                    var exists = await _roleManager.RoleExistsAsync(roleName);
                    if (!exists)
                        return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, $"Role '{roleName}' does not exist");
                }

                // Get current roles
                var currentRoles = await _userManager.GetRolesAsync(user);

                // Remove roles not in new list
                var rolesToRemove = currentRoles.Except(roleNames).ToArray();
                if (rolesToRemove.Any())
                    await _userManager.RemoveFromRolesAsync(user, rolesToRemove);

                // Add new roles
                var rolesToAdd = roleNames.Except(currentRoles).ToArray();
                if (rolesToAdd.Any())
                    await _userManager.AddToRolesAsync(user, rolesToAdd);

                await _auditService.LogAsync(assignedBy, "ROLES_UPDATED", "Admin",
                    $"Updated roles for user {user.Email}: {string.Join(", ", roleNames)}");

                return IdentityApiResponse.Success("Roles updated successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning roles to user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> ChangePasswordAsync(int userId, ChangePasswordRequest request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Password change failed", errors);
                }

                user.PasswordChangedAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);

                // Logout all other devices for security
                await _sessionService.RevokeAllSessionsAsync(userId);

                await _auditService.LogAsync(userId, "PASSWORD_CHANGED", "Security",
                    "Password changed", severity: "Warning");

                return IdentityApiResponse.Success("Password changed successfully. You've been logged out from all other devices.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password for user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> DeactivateUserAsync(int userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                user.IsActive = false;
                await _userManager.UpdateAsync(user);
                await _sessionService.RevokeAllSessionsAsync(userId);

                await _auditService.LogAsync(null, "USER_DEACTIVATED", "Admin", $"Deactivated user: {user.Email}");
                return IdentityApiResponse.Success("User deactivated successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> DeleteAccountAsync(int userId, string password)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                // Verify password before deletion
                var passwordValid = await _userManager.CheckPasswordAsync(user, password);
                if (!passwordValid)
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Invalid password");

                // Soft delete
                user.IsActive = false;
                user.Email = $"deleted_{user.Id}@deleted.local";
                user.UserName = user.Email;
                await _userManager.UpdateAsync(user);

                // Revoke all sessions
                await _sessionService.RevokeAllSessionsAsync(userId);

                await _auditService.LogAsync(userId, "ACCOUNT_DELETED", "User",
                    "User deleted their account", severity: "Warning");

                return IdentityApiResponse.Success("Account deleted successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting account for user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> DeleteUserAsync(int userId, int? deletedBy = null)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                // Soft delete
                user.IsActive = false;
                await _userManager.UpdateAsync(user);

                await _sessionService.RevokeAllSessionsAsync(userId);

                await _auditService.LogAsync(deletedBy, "USER_DELETED", "Admin",
                    $"Deleted user: {user.Email}", severity: "Warning");

                return IdentityApiResponse.Success("User deleted successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> DisableTwoFactorAsync(int userId, string code)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                // Verify the code before disabling
                var isValid = await _userManager.VerifyTwoFactorTokenAsync(
                    user, _userManager.Options.Tokens.AuthenticatorTokenProvider, code);

                if (!isValid)
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Invalid verification code");

                user.TwoFactorRequired = false;
                await _userManager.SetTwoFactorEnabledAsync(user, false);
                await _userManager.UpdateAsync(user);

                await _auditService.LogAsync(userId, "2FA_DISABLED", "Security",
                    "Two-factor authentication disabled", severity: "Warning");

                return IdentityApiResponse.Success("Two-factor authentication disabled");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disabling 2FA for user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse<string>> EnableTwoFactorAsync(int userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse<string>.Failure(ApiStatusCode.NotFound, "User not found");

                // Generate authenticator key
                var key = await _userManager.GetAuthenticatorKeyAsync(user);
                if (string.IsNullOrEmpty(key))
                {
                    await _userManager.ResetAuthenticatorKeyAsync(user);
                    key = await _userManager.GetAuthenticatorKeyAsync(user);
                }

                user.TwoFactorRequired = true;
                await _userManager.UpdateAsync(user);

                await _auditService.LogAsync(userId, "2FA_ENABLED", "Security",
                    "Two-factor authentication enabled", severity: "Info");

                var issuer = "Fint"; // Tên ứng dụng của bạn

                var qrUri = $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(user.Email)}?secret={key}&issuer={Uri.EscapeDataString(issuer)}&digits=6";

                // Sinh ảnh QR (dạng Base64 PNG)
                using var qrGenerator = new QRCodeGenerator();
                using var qrData = qrGenerator.CreateQrCode(qrUri, QRCodeGenerator.ECCLevel.Q);
                using var qrCode = new PngByteQRCode(qrData);
                var qrBytes = qrCode.GetGraphic(20);
                var qrBase64 = Convert.ToBase64String(qrBytes);

                return IdentityApiResponse<string>.Success(qrBase64, "Two-factor authentication enabled.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enabling 2FA for user {UserId}", userId);
                return IdentityApiResponse<string>.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> ForgotPasswordAsync(ForgotPasswordRequest request)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(request.Email);
                if (user == null)
                {
                    // Don't reveal user doesn't exist
                    return IdentityApiResponse.Success("If your email exists, you'll receive a password reset link");
                }

                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                await _emailService.SendPasswordResetAsync(user.Email, token);

                await _auditService.LogAsync(user.Id, "PASSWORD_RESET_REQUESTED", "Security",
                    "Password reset requested");

                return IdentityApiResponse.Success("If your email exists, you'll receive a password reset link");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in forgot password");
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse<List<LoginHistoryResponse>>> GetLoginHistoryAsync(int userId, int limit = 10)
        {
            try
            {
                var loginActions = new[] { "PASSWORD_GRANT_SUCCESS", "PASSWORD_GRANT_FAILED", "REFRESH_TOKEN_SUCCESS" };

                var logs = await _context.AuditLogs
                    .Where(a => a.UserId == userId && loginActions.Contains(a.Action))
                    .OrderByDescending(a => a.Timestamp)
                    .Take(limit)
                    .Select(a => new LoginHistoryResponse
                    {
                        Timestamp = a.Timestamp,
                        Action = a.Action,
                        IpAddress = a.IpAddress,
                        DeviceName = ParseDeviceName(a.UserAgent),
                        Success = a.Action.Contains("SUCCESS")
                    })
                    .ToListAsync();

                return IdentityApiResponse<List<LoginHistoryResponse>>.Success(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting login history for user {UserId}", userId);
                return IdentityApiResponse<List<LoginHistoryResponse>>.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse<Dictionary<string, string>>> GetUserClaimsAsync(int userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse<Dictionary<string, string>>.Failure(ApiStatusCode.NotFound, "User not found");

                var claims = await _userManager.GetClaimsAsync(user);
                var claimsDictionary = claims.ToDictionary(c => c.Type, c => c.Value);

                return IdentityApiResponse<Dictionary<string, string>>.Success(claimsDictionary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting claims for user {UserId}", userId);
                return IdentityApiResponse<Dictionary<string, string>>.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse<string[]>> GetUserRolesAsync(int userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse<string[]>.Failure(ApiStatusCode.NotFound, "User not found");

                var roles = await _userManager.GetRolesAsync(user);
                return IdentityApiResponse<string[]>.Success(roles.ToArray());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting roles for user {UserId}", userId);
                return IdentityApiResponse<string[]>.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse<UserStatsResponse>> GetUserStatsAsync(int userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse<UserStatsResponse>.Failure(ApiStatusCode.NotFound, "User not found");

                var totalLogins = await _context.AuditLogs
                    .CountAsync(a => a.UserId == userId && a.Action == "PASSWORD_GRANT_SUCCESS");

                var activeSessions = await _context.UserSessions
                    .CountAsync(s => s.UserId == userId && s.IsActive);

                var stats = new UserStatsResponse
                {
                    TotalLogins = totalLogins,
                    LastLogin = user.LastLoginAt,
                    FailedLoginAttempts = user.AccessFailedCount,
                    ActiveSessions = activeSessions,
                    PasswordLastChanged = user.PasswordChangedAt,
                    TwoFactorEnabled = user.TwoFactorRequired
                };

                return IdentityApiResponse<UserStatsResponse>.Success(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting stats for user {UserId}", userId);
                return IdentityApiResponse<UserStatsResponse>.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse<TokenResponse>> LoginAsync(LoginRequest request, string? ipAddress, string? userAgent)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(request.UserName);
                if (user == null || !user.IsActive)
                {
                    await _auditService.LogAsync(null, "LOGIN_FAILED", "Auth",
                        $"Invalid credentials for {request.UserName}", ipAddress, userAgent, "Warning");
                    return IdentityApiResponse<TokenResponse>.Failure(ApiStatusCode.BadRequest, "Invalid credentials");
                }

                var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

                if (!result.Succeeded)
                {
                    await _auditService.LogAsync(user.Id, "LOGIN_FAILED", "Auth",
                        GetSignInErrorMessage(result), ipAddress, userAgent, "Warning");
                    return IdentityApiResponse<TokenResponse>.Failure(ApiStatusCode.BadRequest, GetSignInErrorMessage(result));
                }

                user.LastLoginAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);

                await _auditService.LogAsync(user.Id, "LOGIN_SUCCESS", "Auth",
                    "User logged in successfully", ipAddress, userAgent);

                // Token response sẽ được tạo bởi OpenIddict
                return IdentityApiResponse<TokenResponse>.Success(null!, "Login successful");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login for {UserName}", request.UserName);
                return IdentityApiResponse<TokenResponse>.Failure(ApiStatusCode.InternalServerError, "An error occurred during login");
            }
        }

        public async Task<IdentityApiResponse> LogoutAllDevicesAsync(int userId)
        {
            try
            {
                await _sessionService.RevokeAllSessionsAsync(userId);
                await _auditService.LogAsync(userId, "LOGOUT_ALL", "Security",
                    "User logged out from all devices", severity: "Warning");
                return IdentityApiResponse.Success("Logged out from all devices successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout all for user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> LogoutAsync(int userId, string? refreshToken = null)
        {
            try
            {
                if (!string.IsNullOrEmpty(refreshToken))
                {
                    // Revoke specific session
                    var session = await _context.UserSessions
                        .FirstOrDefaultAsync(s => s.UserId == userId && s.RefreshTokenId == refreshToken);

                    if (session != null)
                    {
                        await _sessionService.RevokeSessionAsync(userId, session.Id);
                    }
                }

                await _auditService.LogAsync(userId, "LOGOUT", "Auth", "User logged out");
                return IdentityApiResponse.Success("Logged out successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout for user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred during logout");
            }
        }

        public async Task<IdentityApiResponse> RegisterAsync(RegisterRequest request)
        {
            try
            {
                var existingUser = await _userManager.FindByEmailAsync(request.Email);
                if (existingUser != null)
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Email already registered");

                var user = new User
                {
                    UserName = request.Email,
                    Email = request.Email,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    TimeZone = request.TimeZone ?? "UTC",
                    PreferredLanguage = request.PreferredLanguage ?? "en-US",
                    EmailConfirmed = false,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _userManager.CreateAsync(user, request.Password);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Registration failed", errors);
                }

                await _userManager.AddToRoleAsync(user, "User");

                await SendEmailConfirmationAsync(user.Email);

                await _auditService.LogAsync(user.Id, "USER_REGISTERED", "Auth",
                    $"New user registered: {user.Email}");

                return IdentityApiResponse.Success("Registration successful. Please check your email to confirm your account.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration");
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred during registration");
            }
        }

        public async Task<IdentityApiResponse> RemoveClaimAsync(int userId, string claimType, string claimValue)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                var claim = new Claim(claimType, claimValue);
                var result = await _userManager.RemoveClaimAsync(user, claim);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Failed to remove claim", errors);
                }

                await _auditService.LogAsync(null, "CLAIM_REMOVED", "Admin",
                    $"Removed claim {claimType}={claimValue} from user {user.Email}");

                return IdentityApiResponse.Success("Claim removed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing claim from user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> RemoveRoleAsync(int userId, string roleName, int? removedBy = null)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                var isInRole = await _userManager.IsInRoleAsync(user, roleName);
                if (!isInRole)
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, $"User does not have role '{roleName}'");

                var result = await _userManager.RemoveFromRoleAsync(user, roleName);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Failed to remove role", errors);
                }

                await _auditService.LogAsync(removedBy, "ROLE_REMOVED", "Admin",
                    $"Removed role '{roleName}' from user {user.Email}");

                return IdentityApiResponse.Success($"Role '{roleName}' removed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing role from user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public Task<IdentityApiResponse> ResendEmailConfirmationAsync(string email)
        => SendEmailConfirmationAsync(email);


        public async Task<IdentityApiResponse> ResetPasswordAsync(ResetPasswordRequest request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(request.UserId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                var defaultPassword = await _defaultPasswordService.GetDefaultPasswordAsync(user);
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var result = await _userManager.ResetPasswordAsync(user, token, defaultPassword);

                if (!result.Succeeded)
                {
                    return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "Can't reset password");
                }

                user.PasswordChangedAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);

                await _auditService.LogAsync(
                    request.UserId,
                    "RESET_PASSWORD",
                    "Users",
                    $"Password reset for user: {user.UserName}",
                    _httpContextAccessor.GetClientIp(),
                    _httpContextAccessor.GetHeader("User-Agent")
                );

                return IdentityApiResponse.Success("Password reset successfully");                   
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.InnerException.Message, "Error getting users");
                return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> SendEmailConfirmationAsync(string email)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(email);
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                if (user.EmailConfirmed)
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Email already confirmed");

                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                await _emailService.SendEmailConfirmationAsync(email, token);

                return IdentityApiResponse.Success("Confirmation email sent");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending confirmation email to {Email}", email);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "Failed to send confirmation email");
            }
        }

        public async Task<IdentityApiResponse> UpdateAvatarAsync(int userId, string avatarUrl)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                user.Avatar = avatarUrl;
                await _userManager.UpdateAsync(user);

                await _auditService.LogAsync(userId, "AVATAR_UPDATED", "User", "Avatar updated");
                return IdentityApiResponse.Success("Avatar updated successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating avatar for user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> UpdateUserProfileAsync(int userId, UpdateProfileRequest request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                user.FirstName = request.FirstName;
                user.LastName = request.LastName;
                user.TimeZone = request.TimeZone ?? user.TimeZone;
                user.PreferredLanguage = request.PreferredLanguage ?? user.PreferredLanguage;
                user.Avatar = request.Avatar ?? user.Avatar;

                var result = await _userManager.UpdateAsync(user);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Update failed", errors);
                }

                await _auditService.LogAsync(userId, "PROFILE_UPDATED", "User", "Profile updated");
                return IdentityApiResponse.Success("Profile updated successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile for user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse> ValidateResetTokenAsync(string email, string token)
        {
            throw new NotImplementedException();
        }

        public async Task<IdentityApiResponse> VerifyTwoFactorCodeAsync(int userId, string code)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "User not found");

                var isValid = await _userManager.VerifyTwoFactorTokenAsync(
                    user, _userManager.Options.Tokens.AuthenticatorTokenProvider, code);

                return isValid
                    ? IdentityApiResponse.Success("Code verified successfully")
                    : IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Invalid verification code");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying 2FA code for user {UserId}", userId);
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        #region private method
        private static string GetSignInErrorMessage(SignInResult result)
        {
            if (result.IsLockedOut)
                return "Account is locked due to multiple failed login attempts";
            if (result.IsNotAllowed)
                return "Account is not allowed to sign in. Please confirm your email";
            if (result.RequiresTwoFactor)
                return "Two-factor authentication is required";
            return "Invalid credentials";
        }

        public async Task<IdentityApiResponse> ConfirmEmailAsync(ConfirmEmailRequest request)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(request.Email);
                if (user == null)
                    return IdentityApiResponse.Failure(ApiStatusCode.NotFound, "Invalid confirmation link");

                var result = await _userManager.ConfirmEmailAsync(user, request.Token);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                    return IdentityApiResponse.Failure(ApiStatusCode.BadRequest, "Email confirmation failed", errors);
                }

                await _auditService.LogAsync(user.Id, "EMAIL_CONFIRMED", "Auth", "Email confirmed");
                return IdentityApiResponse.Success("Email confirmed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming email");
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse<UserResponse>> GetUserProfileAsync(int userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse<UserResponse>.Failure(ApiStatusCode.NotFound, "User not found");

                var roles = await _userManager.GetRolesAsync(user);
                var response = MappingExtensions.ToResponse(user, roles.ToList());

                return IdentityApiResponse<UserResponse>.Success(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting profile for user {UserId}", userId);
                return IdentityApiResponse<UserResponse>.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse<UserResponse>> GetUserByIdAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                {
                    return IdentityApiResponse<UserResponse>.Failure(ApiStatusCode.BadRequest, "User not found");
                }

                var roles = await _userManager.GetRolesAsync(user);

                return IdentityApiResponse<UserResponse>.Success(MappingExtensions.ToResponse(user, roles.ToList()));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.InnerException.Message, "Error getting users");
                return IdentityApiResponse<UserResponse>.Failure(ApiStatusCode.BadRequest, "An error occurred");
            }
        }

        public Task<IdentityApiResponse<UserResponse>> GetUserByEmailAsync(string email)
        {
            throw new NotImplementedException();
        }

        public async Task<IdentityApiResponse<IdentityPagedResponse<UserResponse>>> GetUsersAsync(UserFilterRequest filter)
        {
            try
            {
                var query = _userManager.Users.AsQueryable();

                // Apply filters
                if (!string.IsNullOrEmpty(filter.Search))
                {
                    query = query.Where(u =>
                        u.Email.Contains(filter.Search) ||
                        u.FirstName.Contains(filter.Search) ||
                        u.LastName.Contains(filter.Search));
                }

                if (filter.IsActive.HasValue)
                    query = query.Where(u => u.IsActive == filter.IsActive.Value);

                if (filter.CreatedFrom.HasValue)
                    query = query.Where(u => u.CreatedAt >= filter.CreatedFrom.Value);

                if (filter.CreatedTo.HasValue)
                    query = query.Where(u => u.CreatedAt <= filter.CreatedTo.Value);

                // Sorting
                query = filter.SortBy?.ToLower() switch
                {
                    "email" => filter.SortDescending ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
                    "name" => filter.SortDescending ? query.OrderByDescending(u => u.FirstName) : query.OrderBy(u => u.FirstName),
                    "lastlogin" => filter.SortDescending ? query.OrderByDescending(u => u.LastLoginAt) : query.OrderBy(u => u.LastLoginAt),
                    _ => filter.SortDescending ? query.OrderByDescending(u => u.CreatedAt) : query.OrderBy(u => u.CreatedAt)
                };

                var totalCount = await query.CountAsync();
                var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);

                var users = await query
                    .Skip((filter.Page - 1) * filter.PageSize)
                    .Take(filter.PageSize)
                    .ToListAsync();

                // Map to response
                var userResponses = new List<UserResponse>();
                foreach (var user in users)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    userResponses.Add(MappingExtensions.ToResponse(user, roles.ToList()));
                }

                var result = new IdentityPagedResponse<UserResponse>
                {
                    Items = userResponses,
                    PageNumber = filter.Page,
                    PageSize = filter.PageSize,
                    TotalPages = totalPages,
                    TotalCount = totalCount
                };

                return IdentityApiResponse<IdentityPagedResponse<UserResponse>>.Success(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting users");
                return IdentityApiResponse<IdentityPagedResponse<UserResponse>>.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse<UserResponse>> CreateUserAsync(CreateUserRequest request, int? createdBy = null)
        {
            try
            {
                var existingUser = await _userManager.FindByEmailAsync(request.Email);
                if (existingUser != null)
                    return IdentityApiResponse<UserResponse>.Failure(ApiStatusCode.BadRequest, "Email already exists");

                var user = new User
                {
                    UserName = request.Email,
                    Email = request.Email,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    EmailConfirmed = request.EmailConfirmed,
                    TwoFactorRequired = request.TwoFactorRequired,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _userManager.CreateAsync(user, request.Password);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                    return IdentityApiResponse<UserResponse>.Failure(ApiStatusCode.BadRequest, "User creation failed", errors);
                }

                var validRoles = new List<string>();
                if (request.Roles.Any())
                {                   
                    foreach (var roleName in request.Roles)
                    {
                        if (await _roleManager.RoleExistsAsync(roleName))
                        {
                            validRoles.Add(roleName);
                        }
                    }

                    if (validRoles.Any())
                    {
                        await _userManager.AddToRolesAsync(user, validRoles);
                    }
                }

                //Ly do khong dung validRoles vi neu role khong hop le se bi loai bo, dam bao luon lay role moi nhat tai thoi diem request
                var roles = await _userManager.GetRolesAsync(user);

                await _auditService.LogAsync(createdBy, "USER_CREATED", "Admin",
                    $"Created user: {user.Email}");

                return IdentityApiResponse<UserResponse>.Success(MappingExtensions.ToResponse(user, roles.ToList()), "User created successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user");
                return IdentityApiResponse<UserResponse>.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        public async Task<IdentityApiResponse<UserResponse>> UpdateUserAsync(int userId, UpdateUserRequest request, int? updatedBy = null)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return IdentityApiResponse<UserResponse>.Failure(ApiStatusCode.BadRequest, "User not found");

                user.FirstName = request.FirstName;
                user.LastName = request.LastName;
                user.IsActive = request.IsActive;
                user.TwoFactorRequired = request.TwoFactorRequired;

                var result = await _userManager.UpdateAsync(user);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                    return IdentityApiResponse<UserResponse>.Failure(ApiStatusCode.BadRequest, "Update failed", errors);
                }

                // Update roles
                var currentRoles = await _userManager.GetRolesAsync(user);
                var rolesToRemove = currentRoles.Except(request.Roles).ToArray();
                var rolesToAdd = request.Roles.Except(currentRoles).ToArray();

                if (rolesToRemove.Any())
                    await _userManager.RemoveFromRolesAsync(user, rolesToRemove);

                if (rolesToAdd.Any())
                    await _userManager.AddToRolesAsync(user, rolesToAdd);

                //Ly do khong dung validRoles vi neu role khong hop le se bi loai bo, dam bao luon lay role moi nhat tai thoi diem request
                var roles = await _userManager.GetRolesAsync(user);

                await _auditService.LogAsync(updatedBy, "USER_UPDATED", "Admin",
                    $"Updated user: {user.Email}");

                return IdentityApiResponse<UserResponse>.Success(MappingExtensions.ToResponse(user, roles.ToList()), "User updated successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user {UserId}", userId);
                return IdentityApiResponse<UserResponse>.Failure(ApiStatusCode.InternalServerError, "An error occurred");
            }
        }

        #endregion

        private static string ParseDeviceName(string userAgent)
        {
            if (string.IsNullOrEmpty(userAgent))
                return "Unknown Device";

            if (userAgent.Contains("iPhone")) return "iPhone";
            if (userAgent.Contains("iPad")) return "iPad";
            if (userAgent.Contains("Android")) return "Android Device";
            if (userAgent.Contains("Windows")) return "Windows PC";
            if (userAgent.Contains("Mac")) return "Mac";
            if (userAgent.Contains("Linux")) return "Linux PC";
            if (userAgent.Contains("Chrome")) return "Chrome Browser";
            if (userAgent.Contains("Firefox")) return "Firefox Browser";
            if (userAgent.Contains("Safari")) return "Safari Browser";
            if (userAgent.Contains("Edge")) return "Edge Browser";

            return "Unknown Device";
        }
    }
}
