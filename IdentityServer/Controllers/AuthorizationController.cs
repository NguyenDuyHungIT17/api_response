using Application.interfaces;
using Application.Interfaces;
using Domain.Entities.Identity;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using System.Collections.Immutable;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace IdentityServer.Controllers
{
    [ApiController]
    [Route("connect")]
    public class AuthorizationController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IOpenIddictScopeManager _scopeManager;
        private readonly IAuditService _auditService;
        private readonly ITokenLifetimeService _tokenLifetimeService;

        public AuthorizationController(UserManager<User> userManager, SignInManager<User> signInManager,
            IOpenIddictScopeManager scopeManager, IAuditService auditService
            , ITokenLifetimeService tokenLifetimeService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _scopeManager = scopeManager;
            _auditService = auditService;
            _tokenLifetimeService = tokenLifetimeService;
        }

        [HttpGet("~/connect/authorize")]
        [Authorize]
        public async Task<IActionResult> Authorize()
        {
            var request = HttpContext.GetOpenIddictServerRequest()
                ?? throw new InvalidOperationException("OpenIddict request is missing.");

            var user = await _userManager.GetUserAsync(User);
            var principal = await _signInManager.CreateUserPrincipalAsync(user);

            principal.SetScopes(request.GetScopes());
            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        [HttpPost("token")]
        [Produces("application/json")]
        public async Task<IActionResult> Exchange()
        {
            var request = HttpContext.GetOpenIddictServerRequest();
            if (request == null) return BadRequest();

            var clientIp = GetClientIp();
            var userAgent = GetUserAgent();

            if (request.IsPasswordGrantType())
            {
               return await HandlePasswordGrantAsync(request, clientIp, userAgent);
            }

            if (request.IsRefreshTokenGrantType())
            {
                return await HandleRefreshTokenGrantAsync(request, clientIp, userAgent);
            }

            if (request.IsClientCredentialsGrantType())
            {
                return await HandleClientCredentialsGrantTypeAsync(request, clientIp, userAgent);
            }

            return BadRequest();
        }

        [HttpGet("userinfo"), HttpPost("userinfo")]
        [Authorize(AuthenticationSchemes = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)]
        public async Task<IActionResult> Userinfo()
        {
            var userId = User.GetClaim(Claims.Subject);
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                // AUDIT: Invalid token - user not found
                await _auditService.LogAsync(
                    userId: int.Parse(userId),
                    action: "USERINFO_FAILED",
                    resource: "OAuth2",
                    details: "User no longer exists",
                    ipAddress: GetClientIp(),
                    userAgent: GetUserAgent(),
                    severity: "Warning");

                return Challenge(
                    authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                    properties: new AuthenticationProperties(new Dictionary<string, string>
                    {
                        [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidToken,
                        [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] =
                            "The access token is bound to an account that no longer exists."
                    }));
            }

            var claims = new Dictionary<string, object>
            {
                [Claims.Subject] = userId
            };

            if (User.HasScope(Scopes.Email))
            {
                claims[Claims.Email] = user.Email;
                claims[Claims.EmailVerified] = user.EmailConfirmed;
            }

            if (User.HasScope(Scopes.Profile))
            {
                claims[Claims.Name] = user.FullName;
                claims[Claims.GivenName] = user.FirstName;
                claims[Claims.FamilyName] = user.LastName;
                claims[Claims.PreferredUsername] = user.UserName;
            }

            if (User.HasScope(Scopes.Roles))
            {
                claims[Claims.Role] = await _userManager.GetRolesAsync(user);
            }

            // AUDIT: Userinfo accessed
            await _auditService.LogAsync(
                userId: user.Id,
                action: "USERINFO_ACCESSED",
                resource: "OAuth2",
                details: "User information accessed",
                ipAddress: GetClientIp(),
                userAgent: GetUserAgent(),
                severity: "Info");

            return Ok(claims);
        }

        [HttpPost("introspect")]
        [Produces("application/json")]
        public async Task<IActionResult> Introspect()
        {
            // OpenIddict tự động xử lý introspection
            // Chỉ cần validate user còn tồn tại
            var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

            if (!result.Succeeded)
            {
                return Ok(new { active = false });
            }

            var userId = result.Principal?.GetClaim(Claims.Subject);
            if (!string.IsNullOrEmpty(userId))
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return Ok(new { active = false });
                }
            }

            // Token is valid
            return Ok(new
            {
                active = true,
                sub = userId,
                client_id = result.Principal?.GetClaim(Claims.ClientId),
                token_type = "Bearer",
                scope = string.Join(" ", result.Principal?.GetScopes().ToArray() ?? Array.Empty<string>())
            });
        }

        // =======================================================================================
        // REVOCATION ENDPOINT - Revoke tokens
        // =======================================================================================

        [HttpPost("revoke")]
        [Produces("application/json")]
        public async Task<IActionResult> Revoke()
        {
            var request = HttpContext.GetOpenIddictServerRequest();
            if (request == null) return BadRequest();

            var clientIp = GetClientIp();
            var userAgent = GetUserAgent();

            // Try to get user from token
            var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

            int? userId = null;
            string username = "Unknown";

            if (result.Succeeded && result.Principal != null)
            {
                var userIdClaim = result.Principal.GetClaim(Claims.Subject);
                if (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out var parsedUserId))
                {
                    userId = parsedUserId;
                    var user = await _userManager.FindByIdAsync(userIdClaim);
                    username = user?.UserName ?? "Unknown";
                }
            }

            await Task.CompletedTask;

            // AUDIT: Token revoked
            await _auditService.LogAsync(
                userId: userId,
                action: "TOKEN_REVOKED",
                resource: "OAuth2",
                details: $"Token revoked by {(userId.HasValue ? "user" : "client")}",
                ipAddress: clientIp,
                userAgent: userAgent,
                severity: "Warning",
                metadata: new Dictionary<string, string>
                {
                    ["username"] = username,
                    ["client_id"] = request?.ClientId ?? "Unknown",
                    ["token_type"] = request?.TokenTypeHint ?? "Unknown"
                });

            return Ok();
        }

        private static IEnumerable<string> GetDestinations(Claim claim)
        {
            // QUAN TRỌNG: Destination xác định claim xuất hiện ở đâu
            // - AccessToken: Dùng cho API authorization
            // - IdentityToken: Dùng cho authentication, trả về client

            // Danh sách claim types cho mỗi scope
            var profileClaims = new[]
            {
                Claims.Name,
                Claims.GivenName,
                Claims.FamilyName,
                Claims.MiddleName,
                Claims.Nickname,
                Claims.PreferredUsername,
                Claims.Profile,
                Claims.Picture,
                Claims.Website,
                Claims.Gender,
                Claims.Birthdate,
                Claims.Zoneinfo,
                Claims.Locale,
                Claims.UpdatedAt
            };

            var emailClaims = new[]
            {
                Claims.Email,
                Claims.EmailVerified
            };

            var phoneClaims = new[]
            {
                Claims.PhoneNumber,
                Claims.PhoneNumberVerified
            };

            var addressClaims = new[]
            {
                Claims.Address
            };

            // Xác định claim thuộc scope nào và add vào destinations
            switch (claim.Type)
            {
                // Subject luôn có trong mọi token
                case Claims.Subject:
                    yield return Destinations.AccessToken;
                    yield return Destinations.IdentityToken;
                    break;

                // Profile claims
                case var type when profileClaims.Contains(type):
                    yield return Destinations.AccessToken;
                    yield return Destinations.IdentityToken;
                    break;

                // Email claims
                case var type when emailClaims.Contains(type):
                    yield return Destinations.AccessToken;
                    yield return Destinations.IdentityToken;
                    break;

                // Phone claims
                case var type when phoneClaims.Contains(type):
                    yield return Destinations.AccessToken;
                    break;

                // Address claims
                case var type when addressClaims.Contains(type):
                    yield return Destinations.AccessToken;
                    break;

                // Role claims - chỉ trong access token
                case Claims.Role:
                    yield return Destinations.AccessToken;
                    break;

                // Default: chỉ access token
                default:
                    yield return Destinations.AccessToken;
                    break;
            }
        }

        private async Task<IActionResult> HandlePasswordGrantAsync(OpenIddictRequest request, string? clientIp, string? userAgent)
        {
            try
            {
                var user = await _userManager.FindByNameAsync(request.Username);
                if (user == null || !user.IsActive)
                {
                    // AUDIT: Failed login - user not found
                    await _auditService.LogAsync(
                        userId: null,
                        action: "PASSWORD_GRANT_FAILED",
                        resource: "OAuth2",
                        details: $"User not found: {request.Username}",
                        ipAddress: clientIp,
                        userAgent: userAgent,
                        severity: "Warning",
                        metadata: new Dictionary<string, string>
                        {
                            ["client_id"] = request.ClientId,
                            ["username"] = request.Username,
                            ["reason"] = "user_not_found"
                        });

                    return ForbidWithError(Errors.InvalidGrant, "Invalid credentials.");
                }

                var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
                if (!result.Succeeded)
                {
                    var reason = result.IsLockedOut ? "account_locked" :
                        result.IsNotAllowed ? "not_allowed" :
                        result.RequiresTwoFactor ? "2fa_required" :
                        "invalid_password";


                    // AUDIT: Failed login
                    await _auditService.LogAsync(
                        userId: user.Id,
                        action: "PASSWORD_GRANT_FAILED",
                        resource: "OAuth2",
                        details: $"Login failed: {reason}",
                        ipAddress: clientIp,
                        userAgent: userAgent,
                        severity: "Warning",
                        metadata: new Dictionary<string, string>
                        {
                            ["client_id"] = request.ClientId,
                            ["username"] = request.Username,
                            ["reason"] = reason,
                            ["failed_attempts"] = user.AccessFailedCount.ToString()
                        });

                    var errorMessage = result.IsLockedOut ? "Account is locked." :
                              result.IsNotAllowed ? "Please verify your email." :
                              result.RequiresTwoFactor ? "Two-factor authentication required." :
                              "Invalid credentials.";

                    return ForbidWithError(Errors.InvalidGrant, errorMessage);
                }

                user.LastLoginAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);

                await _auditService.LogAsync(user.Id, "LOGIN", "Auth", "User logged in");              

                return await IssueTokensAsync(user, request, clientIp, userAgent);
            }
            catch (Exception ex)
            {
                return ForbidWithError(Errors.ServerError, ex.Message);
            }
        }

        private async Task<IActionResult> HandleRefreshTokenGrantAsync(OpenIddictRequest request, string? clientIp, string? userAgent)
        {
            try
            {
                var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

                if (!result.Succeeded)
                {
                    // AUDIT: Invalid refresh token
                    await _auditService.LogAsync(
                        userId: null,
                        action: "REFRESH_TOKEN_FAILED",
                        resource: "OAuth2",
                        details: "Invalid or expired refresh token",
                        ipAddress: clientIp,
                        userAgent: userAgent,
                        severity: "Warning",
                        metadata: new Dictionary<string, string>
                        {
                            ["client_id"] = request.ClientId,
                            ["reason"] = "invalid_token"
                        });

                    return ForbidWithError(Errors.InvalidGrant, "The refresh token is no longer valid.");
                }

                var userId = result.Principal.GetClaim(Claims.Subject);
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null || !user.IsActive)
                {
                    // AUDIT: Invalid refresh token
                    await _auditService.LogAsync(
                        userId: null,
                        action: "REFRESH_TOKEN_FAILED",
                        resource: "OAuth2",
                        details: "Invalid or expired refresh token",
                        ipAddress: clientIp,
                        userAgent: userAgent,
                        severity: "Warning",
                        metadata: new Dictionary<string, string>
                        {
                            ["client_id"] = request.ClientId,
                            ["reason"] = "invalid_token"
                        });


                    return ForbidWithError(Errors.InvalidGrant, "The refresh token is no longer valid.");
                }

                if (!await _signInManager.CanSignInAsync(user))
                {
                    // AUDIT: User cannot sign in
                    await _auditService.LogAsync(
                        userId: user.Id,
                        action: "REFRESH_TOKEN_FAILED",
                        resource: "OAuth2",
                        details: "User not allowed to sign in",
                        ipAddress: clientIp,
                        userAgent: userAgent,
                        severity: "Warning",
                        metadata: new Dictionary<string, string>
                        {
                            ["client_id"] = request.ClientId,
                            ["reason"] = "user_not_allowed"
                        });

                    return ForbidWithError(Errors.InvalidGrant, "The user is no longer allowed to sign in.");                   
                }
             
                // 5. Update last login
                user.LastLoginAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);

                return await IssueTokensAsync(user, request, clientIp, userAgent);
            }
            catch (Exception ex)
            {
                return ForbidWithError(Errors.ServerError, ex.Message);
            }
        }

        private async Task<IActionResult> HandleClientCredentialsGrantTypeAsync(OpenIddictRequest request, string? clientIp, string? userAgent)
        {
            try
            {
                var identity = new ClaimsIdentity(
                    OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                    Claims.Name,
                    Claims.Role);

                identity.SetClaim(Claims.Subject, request.ClientId)
                       .SetClaim(Claims.Name, request.ClientId);

                identity.SetScopes(request.GetScopes());
                identity.SetDestinations(GetDestinations);

                var principal = new ClaimsPrincipal(identity);

                //Override theo database
                var settings = await _tokenLifetimeService.GetSettingsAsync(request.ClientId);

                if (settings != null && settings.Id > 0)
                {
                    // Có config trong database → Override default
                    principal.SetAccessTokenLifetime(
                        TimeSpan.FromSeconds(settings.AccessTokenLifetime));

                    principal.SetRefreshTokenLifetime(
                        TimeSpan.FromSeconds(settings.RefreshTokenLifetime));
                }

                // AUDIT: Service account token issued
                await _auditService.LogAsync(
                    userId: null,
                    action: "CLIENT_CREDENTIALS_GRANT_SUCCESS",
                    resource: "OAuth2",
                    details: $"Service token issued for client: {clientIp}",
                    ipAddress: clientIp,
                    userAgent: userAgent,
                    severity: "Info",
                    metadata: new Dictionary<string, string>
                    {
                        ["client_id"] = request.ClientId,
                        ["scopes"] = string.Join(" ", request.GetScopes())
                    });

                return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            }
            catch (Exception ex)
            {
                return ForbidWithError(Errors.ServerError, ex.Message);
            }
        }

        private string GetClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        private string GetUserAgent() => HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        private async Task<IActionResult> IssueTokensAsync(User user, OpenIddictRequest request, string? clientIp, string? userAgent)
        {
            var identity = new ClaimsIdentity(
                    OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                    Claims.Name,
                    Claims.Role);

            //Lấy claim cấu hình từ theo user
            var lstClaim = await _userManager.GetClaimsAsync(user);

            lstClaim.ToList().ForEach(c => identity.AddClaim(c));

            identity.SetClaim(Claims.Subject, user.Id.ToString());

            var scopes = request.GetScopes();

            // Scope: profile
            if (scopes.Contains(Scopes.Profile))
            {
                identity.SetClaim(Claims.Name, user.FullName);
                identity.SetClaim(Claims.GivenName, user.FirstName);
                identity.SetClaim(Claims.FamilyName, user.LastName);
                identity.SetClaim(Claims.Picture, user.Avatar);

                if (user.BirthDate.HasValue)
                {
                    identity.SetClaim(Claims.Birthdate, user.BirthDate.Value.ToString("yyyy-MM-dd"));
                }

                if (!string.IsNullOrEmpty(user.Gender))
                {
                    identity.SetClaim(Claims.Gender, user.Gender);
                }
            }

            // Scope: email
            if (scopes.Contains(Scopes.Email))
            {
                identity.SetClaim(Claims.Email, user.Email);
                identity.SetClaim(Claims.EmailVerified, user.EmailConfirmed.ToString().ToLower());
            }

            // Scope: phone
            if (scopes.Contains(Scopes.Phone))
            {
                identity.SetClaim(Claims.PhoneNumber, user.PhoneNumber ?? "");
                identity.SetClaim(Claims.PhoneNumberVerified, user.PhoneNumberConfirmed.ToString().ToLower());
            }

            if (scopes.Contains(Scopes.Roles))
            {
                var roles = await _userManager.GetRolesAsync(user);
                identity.SetClaims(Claims.Role, roles.ToImmutableArray());
            }

            identity.SetScopes(scopes);

            var lstsource = new List<string>();
            await foreach (var resource in _scopeManager.ListResourcesAsync(identity.GetScopes()))
            {
                lstsource.Add(resource);
            }
            identity.SetResources(lstsource.ToImmutableArray());
            identity.SetDestinations(GetDestinations);

            var principal = new ClaimsPrincipal(identity);

            //Override theo database
            var settings = await _tokenLifetimeService.GetSettingsAsync(request.ClientId);

            if (settings != null && settings.Id > 0)
            {
                // Có config trong database → Override default
                principal.SetAccessTokenLifetime(
                    TimeSpan.FromSeconds(settings.AccessTokenLifetime));

                principal.SetRefreshTokenLifetime(
                    TimeSpan.FromSeconds(settings.RefreshTokenLifetime));
            }

            await _auditService.LogAsync(
                userId: user.Id,
                action: "PASSWORD_GRANT_SUCCESS",
                resource: "OAuth2",
                details: $"User logged in successfully",
                ipAddress: clientIp,
                userAgent: userAgent,
                severity: "Info",
                metadata: new Dictionary<string, string>
                {
                    ["client_id"] = request.ClientId,
                    ["username"] = request.Username,
                    ["scopes"] = string.Join(" ", request.GetScopes())
                });

            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        private IActionResult ForbidWithError(string error, string errorDescription)
        {
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = errorDescription
                }));
        }
    }
}
