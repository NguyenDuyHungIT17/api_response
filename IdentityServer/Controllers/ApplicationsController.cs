using Application.Requests;
using Application.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;
using System.Security.Cryptography;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace IdentityServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class ApplicationsController : IdentityBaseController
    {
        private readonly IOpenIddictApplicationManager _applicationManager;
        private readonly IOpenIddictScopeManager _scopeManager;
        private readonly ILogger<ApplicationsController> _logger;

        public ApplicationsController(IOpenIddictApplicationManager applicationManager, IOpenIddictScopeManager scopeManager, ILogger<ApplicationsController> logger)
        {
            _applicationManager = applicationManager;
            _scopeManager = scopeManager;
            _logger = logger;
        }

        /// <summary>
        /// GET /api/applications - Lấy danh sách OAuth clients
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(IdentityPagedResponse<ApplicationResponse>), 200)]
        public async Task<ActionResult<IdentityPagedResponse<ApplicationResponse>>> GetApplications(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var applications = new List<ApplicationResponse>();
                var totalCount = await _applicationManager.CountAsync(cancellationToken);

                await foreach (var app in _applicationManager.ListAsync(
                    count: pageSize,
                    offset: (page - 1) * pageSize,
                    cancellationToken: cancellationToken))
                {
                    var clientId = await _applicationManager.GetClientIdAsync(app, cancellationToken);
                    var displayName = await _applicationManager.GetDisplayNameAsync(app, cancellationToken);

                    // Filter by search query
                    if (!string.IsNullOrEmpty(search))
                    {
                        bool matchSearch =
                            clientId?.Contains(search, StringComparison.OrdinalIgnoreCase) == true ||
                            displayName?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;

                        if (!matchSearch) continue;
                    }

                    applications.Add(await MapToResponseAsync(app, cancellationToken, includeSecret: false));
                }

                return Ok(new IdentityPagedResponse<ApplicationResponse>
                {
                    Items = applications,
                    TotalCount = totalCount,
                    PageNumber = page,
                    PageSize = pageSize,
                    TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting applications");
                return StatusCode(500, new { error = "Lỗi khi lấy danh sách applications" });
            }
        }

        /// <summary>
        /// GET /api/applications/{clientId} - Lấy chi tiết client
        /// </summary>
        [HttpGet("{clientId}")]
        [ProducesResponseType(typeof(ApplicationResponse), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<ApplicationResponse>> GetApplication(
            string clientId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var app = await _applicationManager.FindByClientIdAsync(clientId, cancellationToken);

                if (app == null)
                {
                    return NotFound(new { error = $"Client '{clientId}' không tồn tại" });
                }

                var response = await MapToResponseAsync(app, cancellationToken, includeSecret: false);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting application {ClientId}", clientId);
                return StatusCode(500, new { error = "Lỗi khi lấy thông tin application" });
            }
        }

        /// <summary>
        /// POST /api/applications - Tạo OAuth client mới
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(ApplicationResponse), 201)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<ApplicationResponse>> CreateApplication(
            [FromBody] CreateApplicationRequest request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Kiểm tra client đã tồn tại chưa
                var existingApp = await _applicationManager.FindByClientIdAsync(
                    request.ClientId, cancellationToken);

                if (existingApp != null)
                {
                    return BadRequest(new { error = $"Client '{request.ClientId}' đã tồn tại" });
                }

                // Validate redirect URIs
                if (request.RedirectUris?.Any() == true)
                {
                    foreach (var uri in request.RedirectUris)
                    {
                        if (!Uri.TryCreate(uri, UriKind.Absolute, out _))
                        {
                            return BadRequest(new { error = $"Redirect URI không hợp lệ: {uri}" });
                        }
                    }
                }

                // Validate post logout redirect URIs
                if (request.PostLogoutRedirectUris?.Any() == true)
                {
                    foreach (var uri in request.PostLogoutRedirectUris)
                    {
                        if (!Uri.TryCreate(uri, UriKind.Absolute, out _))
                        {
                            return BadRequest(new { error = $"Post logout redirect URI không hợp lệ: {uri}" });
                        }
                    }
                }

                // Generate client secret nếu là Confidential client
                string? clientSecret = null;
                if (request.ClientType == ClientTypes.Confidential)
                {
                    clientSecret = GenerateClientSecret();
                }

                // Tạo application descriptor
                var descriptor = new OpenIddictApplicationDescriptor
                {
                    ClientId = request.ClientId,
                    ClientSecret = clientSecret,
                    DisplayName = request.DisplayName ?? request.ClientId,
                    ClientType = request.ClientType ?? ClientTypes.Public,
                    ConsentType = request.ConsentType ?? ConsentTypes.Explicit
                };

                // Add redirect URIs
                if (request.RedirectUris?.Any() == true)
                {
                    foreach (var uri in request.RedirectUris)
                    {
                        descriptor.RedirectUris.Add(new Uri(uri));
                    }
                }

                // Add post logout redirect URIs
                if (request.PostLogoutRedirectUris?.Any() == true)
                {
                    foreach (var uri in request.PostLogoutRedirectUris)
                    {
                        descriptor.PostLogoutRedirectUris.Add(new Uri(uri));
                    }
                }

                // Add permissions
                AddPermissions(descriptor, request);

                // Tạo application trong database
                var app = await _applicationManager.CreateAsync(descriptor, cancellationToken);

                var response = await MapToResponseAsync(app, cancellationToken, includeSecret: true);

                // Chỉ trả về secret 1 lần duy nhất khi tạo
                response.ClientSecret = clientSecret;

                _logger.LogInformation("Application '{ClientId}' đã được tạo", request.ClientId);

                return CreatedAtAction(
                    nameof(GetApplication),
                    new { clientId = request.ClientId },
                    response
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating application");
                return StatusCode(500, new { error = "Lỗi khi tạo application" });
            }
        }

        /// <summary>
        /// PUT /api/applications/{clientId} - Cập nhật client
        /// </summary>
        [HttpPut("{clientId}")]
        [ProducesResponseType(typeof(ApplicationResponse), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<ApplicationResponse>> UpdateApplication(
            string clientId,
            [FromBody] UpdateApplicationRequest request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var app = await _applicationManager.FindByClientIdAsync(clientId, cancellationToken);

                if (app == null)
                {
                    return NotFound(new { error = $"Client '{clientId}' không tồn tại" });
                }

                // Lấy descriptor hiện tại
                var descriptor = new OpenIddictApplicationDescriptor();
                await _applicationManager.PopulateAsync(descriptor, app, cancellationToken);

                // Cập nhật các trường nếu được cung cấp
                if (!string.IsNullOrEmpty(request.DisplayName))
                {
                    descriptor.DisplayName = request.DisplayName;
                }

                if (!string.IsNullOrEmpty(request.ClientType))
                {
                    descriptor.ClientType = request.ClientType;
                }

                if (!string.IsNullOrEmpty(request.ConsentType))
                {
                    descriptor.ConsentType = request.ConsentType;
                }

                // Cập nhật redirect URIs
                if (request.RedirectUris != null)
                {
                    descriptor.RedirectUris.Clear();
                    foreach (var uri in request.RedirectUris)
                    {
                        if (Uri.TryCreate(uri, UriKind.Absolute, out var validUri))
                        {
                            descriptor.RedirectUris.Add(validUri);
                        }
                    }
                }

                // Cập nhật post logout redirect URIs
                if (request.PostLogoutRedirectUris != null)
                {
                    descriptor.PostLogoutRedirectUris.Clear();
                    foreach (var uri in request.PostLogoutRedirectUris)
                    {
                        if (Uri.TryCreate(uri, UriKind.Absolute, out var validUri))
                        {
                            descriptor.PostLogoutRedirectUris.Add(validUri);
                        }
                    }
                }

                // Cập nhật permissions
                if (request.Permissions != null)
                {
                    descriptor.Permissions.Clear();
                    AddPermissionsFromList(descriptor, request.Permissions);
                }

                // Cập nhật application
                await _applicationManager.UpdateAsync(app, descriptor, cancellationToken);

                var response = await MapToResponseAsync(app, cancellationToken, includeSecret: false);

                _logger.LogInformation("Application '{ClientId}' đã được cập nhật", clientId);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating application {ClientId}", clientId);
                return StatusCode(500, new { error = "Lỗi khi cập nhật application" });
            }
        }

        /// <summary>
        /// DELETE /api/applications/{clientId} - Xóa client
        /// </summary>
        [HttpDelete("{clientId}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> DeleteApplication(
            string clientId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var app = await _applicationManager.FindByClientIdAsync(clientId, cancellationToken);

                if (app == null)
                {
                    return NotFound(new { error = $"Client '{clientId}' không tồn tại" });
                }

                // Xóa application (sẽ cascade xóa tokens và authorizations liên quan)
                await _applicationManager.DeleteAsync(app, cancellationToken);

                _logger.LogInformation("Application '{ClientId}' đã được xóa", clientId);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting application {ClientId}", clientId);
                return StatusCode(500, new { error = "Lỗi khi xóa application" });
            }
        }

        /// <summary>
        /// POST /api/applications/{clientId}/regenerate-secret - Tạo lại client secret
        /// </summary>
        [HttpPost("{clientId}/regenerate-secret")]
        [ProducesResponseType(typeof(RegenerateSecretResponse), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<RegenerateSecretResponse>> RegenerateSecret(
            string clientId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var app = await _applicationManager.FindByClientIdAsync(clientId, cancellationToken);

                if (app == null)
                {
                    return NotFound(new { error = $"Client '{clientId}' không tồn tại" });
                }

                // Kiểm tra client type
                var clientType = await _applicationManager.GetClientTypeAsync(app, cancellationToken);
                if (clientType != ClientTypes.Confidential)
                {
                    return BadRequest(new
                    {
                        error = "Chỉ có thể regenerate secret cho Confidential clients"
                    });
                }

                // Generate secret mới
                var newSecret = GenerateClientSecret();

                // Cập nhật secret
                var descriptor = new OpenIddictApplicationDescriptor();
                await _applicationManager.PopulateAsync(descriptor, app, cancellationToken);
                descriptor.ClientSecret = newSecret;

                await _applicationManager.UpdateAsync(app, descriptor, cancellationToken);

                _logger.LogWarning(
                    "Client secret đã được regenerate cho application '{ClientId}'",
                    clientId);

                return Ok(new RegenerateSecretResponse
                {
                    ClientId = clientId,
                    ClientSecret = newSecret,
                    RegeneratedAt = DateTime.UtcNow,
                    Warning = "Lưu secret này ngay! Bạn sẽ không thể xem lại."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error regenerating secret for {ClientId}", clientId);
                return StatusCode(500, new { error = "Lỗi khi regenerate secret" });
            }
        }

        // ========================================
        // HELPER METHODS
        // ========================================

        private async Task<ApplicationResponse> MapToResponseAsync(
            object app,
            CancellationToken cancellationToken,
            bool includeSecret = false)
        {
            var response = new ApplicationResponse
            {
                Id = await _applicationManager.GetIdAsync(app, cancellationToken),
                ClientId = await _applicationManager.GetClientIdAsync(app, cancellationToken),
                DisplayName = await _applicationManager.GetDisplayNameAsync(app, cancellationToken),
                ClientType = await _applicationManager.GetClientTypeAsync(app, cancellationToken),
                ConsentType = await _applicationManager.GetConsentTypeAsync(app, cancellationToken),
                RedirectUris = (await _applicationManager.GetRedirectUrisAsync(app, cancellationToken))
                    .Select(u => u.ToString()).ToList(),
                PostLogoutRedirectUris = (await _applicationManager.GetPostLogoutRedirectUrisAsync(app, cancellationToken))
                    .Select(u => u.ToString()).ToList(),
                Permissions = (await _applicationManager.GetPermissionsAsync(app, cancellationToken)).ToList()
            };

            // Chỉ include secret khi tạo mới hoặc regenerate
            if (includeSecret)
            {
                // Lấy thông tin client (tùy cách bạn extend entity)
                var clientId = await _applicationManager.GetClientIdAsync(app, cancellationToken);

                // ⚠️ Không có API public nào để lấy ClientSecret trực tiếp
                // Thường bạn sẽ phải cast sang entity của mình
                if (app is OpenIddictEntityFrameworkCoreApplication efApp)
                {
                    var clientSecret = efApp.ClientSecret;
                    response.ClientSecret = clientSecret;
                }
            }

            return response;
        }

        private void AddPermissions(
            OpenIddictApplicationDescriptor descriptor,
            CreateApplicationRequest request)
        {
            // Endpoints
            if (request.AllowAuthorizationCodeFlow)
                descriptor.Permissions.Add(Permissions.Endpoints.Authorization);

            if (request.AllowTokenEndpoint)
                descriptor.Permissions.Add(Permissions.Endpoints.Token);

            if (request.AllowIntrospection)
                descriptor.Permissions.Add(Permissions.Endpoints.Introspection);

            if (request.AllowRevocation)
                descriptor.Permissions.Add(Permissions.Endpoints.Revocation);

            if (request.AllowLogout)
                descriptor.Permissions.Add(Permissions.Endpoints.EndSession);

            // Grant types
            if (request.AllowAuthorizationCodeFlow)
                descriptor.Permissions.Add(Permissions.GrantTypes.AuthorizationCode);

            if (request.AllowClientCredentials)
                descriptor.Permissions.Add(Permissions.GrantTypes.ClientCredentials);

            if (request.AllowRefreshToken)
                descriptor.Permissions.Add(Permissions.GrantTypes.RefreshToken);

            if (request.AllowPassword)
                descriptor.Permissions.Add(Permissions.GrantTypes.Password);

            if (request.AllowImplicit)
                descriptor.Permissions.Add(Permissions.GrantTypes.Implicit);

            if (request.AllowDeviceCode)
                descriptor.Permissions.Add(Permissions.GrantTypes.DeviceCode);

            // Response types
            if (request.AllowAuthorizationCodeFlow)
                descriptor.Permissions.Add(Permissions.ResponseTypes.Code);

            if (request.AllowImplicit)
            {
                descriptor.Permissions.Add(Permissions.ResponseTypes.Token);
                descriptor.Permissions.Add(Permissions.ResponseTypes.IdToken);
            }

            // Scopes
            if (request.Scopes?.Any() == true)
            {
                foreach (var scope in request.Scopes)
                {
                    descriptor.Permissions.Add(Permissions.Prefixes.Scope + scope);
                }
            }
        }

        private void AddPermissionsFromList(
            OpenIddictApplicationDescriptor descriptor,
            List<string> permissions)
        {
            foreach (var permission in permissions)
            {
                descriptor.Permissions.Add(permission);
            }
        }

        private string GenerateClientSecret()
        {
            // Generate 32-byte random secret
            var bytes = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }
    }
}
