using Application.Interfaces;
using Application.Requests;
using Application.Responses;
using Domain.Entities.Bussiness;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace IdentityServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class TokenLifetimeController : ControllerBase
    {
        private readonly ITokenLifetimeService _tokenLifetimeService;

        public TokenLifetimeController(ITokenLifetimeService tokenLifetimeService)
        {
            _tokenLifetimeService = tokenLifetimeService;
        }

        /// <summary>
        /// GET /api/tokenlifetime - Lấy global settings
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<TokenLifetimeResponse>> GetGlobalSettings()
        {
            var settings = await _tokenLifetimeService.GetSettingsAsync(null);
            return Ok(MapToResponse(settings));
        }

        /// <summary>
        /// GET /api/tokenlifetime/{clientId} - Lấy settings của client
        /// </summary>
        [HttpGet("{clientId}")]
        public async Task<ActionResult<TokenLifetimeResponse>> GetClientSettings(string clientId)
        {
            var settings = await _tokenLifetimeService.GetSettingsAsync(clientId);
            return Ok(MapToResponse(settings));
        }

        /// <summary>
        /// PUT /api/tokenlifetime - Update global settings
        /// </summary>
        [HttpPut]
        public async Task<IActionResult> UpdateGlobalSettings(
            [FromBody] UpdateTokenLifetimeRequest request)
        {
            var settings = MapToEntity(request, null);
            settings.UpdatedBy = User.FindFirst(Claims.Subject)?.Value;

            await _tokenLifetimeService.UpdateSettingsAsync(null, settings);
            return Ok(new { message = "Global token lifetime updated" });
        }

        /// <summary>
        /// PUT /api/tokenlifetime/{clientId} - Update client settings
        /// </summary>
        [HttpPut("{clientId}")]
        public async Task<IActionResult> UpdateClientSettings(
            string clientId,
            [FromBody] UpdateTokenLifetimeRequest request)
        {
            var settings = MapToEntity(request, clientId);
            settings.UpdatedBy = User.FindFirst(Claims.Subject)?.Value;

            await _tokenLifetimeService.UpdateSettingsAsync(clientId, settings);
            return Ok(new { message = $"Token lifetime updated for client {clientId}" });
        }

        private TokenLifetimeResponse MapToResponse(TokenLifetimeSettings settings)
        {
            return new TokenLifetimeResponse
            {
                ClientId = settings.ClientId,
                AccessTokenLifetime = settings.AccessTokenLifetime,
                IdentityTokenLifetime = settings.IdentityTokenLifetime,
                RefreshTokenLifetime = settings.RefreshTokenLifetime,
                AuthorizationCodeLifetime = settings.AuthorizationCodeLifetime,
                DeviceCodeLifetime = settings.DeviceCodeLifetime,
                AbsoluteRefreshTokenLifetime = settings.AbsoluteRefreshTokenLifetime,
                UseRefreshTokenSliding = settings.UseRefreshTokenSliding,
                AllowRememberMe = settings.AllowRememberMe,
                RememberMeTokenLifetime = settings.RememberMeTokenLifetime
            };
        }

        private TokenLifetimeSettings MapToEntity(UpdateTokenLifetimeRequest request, string? clientId)
        {
            return new TokenLifetimeSettings
            {
                ClientId = clientId,
                AccessTokenLifetime = request.AccessTokenLifetime,
                IdentityTokenLifetime = request.IdentityTokenLifetime,
                RefreshTokenLifetime = request.RefreshTokenLifetime,
                AuthorizationCodeLifetime = request.AuthorizationCodeLifetime,
                DeviceCodeLifetime = request.DeviceCodeLifetime,
                AbsoluteRefreshTokenLifetime = request.AbsoluteRefreshTokenLifetime,
                UseRefreshTokenSliding = request.UseRefreshTokenSliding,
                AllowRememberMe = request.AllowRememberMe,
                RememberMeTokenLifetime = request.RememberMeTokenLifetime
            };
        }
    }
}
