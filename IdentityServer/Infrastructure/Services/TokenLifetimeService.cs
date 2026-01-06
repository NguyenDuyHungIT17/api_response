using Application.Interfaces;
using Domain.Entities.Bussiness;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services
{
    public class TokenLifetimeService : ITokenLifetimeService
    {
        private readonly IdentityServerDbContext _context;
        private readonly IMemoryCache _cache;
        private readonly ILogger<TokenLifetimeService> _logger;

        public TokenLifetimeService(IdentityServerDbContext context, IMemoryCache cache, ILogger<TokenLifetimeService> logger)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
        }

        /// <summary>
        /// Lấy settings theo client (có cache)
        /// </summary>
        public async Task<TokenLifetimeSettings> GetSettingsAsync(string? clientId)
        {
            var cacheKey = $"token_lifetime_{clientId ?? "global"}";

            if (_cache.TryGetValue(cacheKey, out TokenLifetimeSettings? settings) && settings != null)
            {
                return settings;
            }

            // Tìm client-specific settings
            if (!string.IsNullOrEmpty(clientId))
            {
                settings = await _context.TokenLifetimeSettings
                    .FirstOrDefaultAsync(s => s.ClientId == clientId);
            }

            // Fallback to global settings
            settings ??= await _context.TokenLifetimeSettings
                .FirstOrDefaultAsync(s => s.ClientId == null);

            // Fallback to default
            settings ??= new TokenLifetimeSettings();

            // Cache 5 phút
            _cache.Set(cacheKey, settings, TimeSpan.FromMinutes(5));

            return settings;
        }

        /// <summary>
        /// Lấy hoặc tạo default settings
        /// </summary>
        public async Task<TokenLifetimeSettings> GetOrCreateDefaultAsync(string? clientId)
        {
            var settings = await GetSettingsAsync(clientId);

            if (settings.Id == 0) // Chưa có trong DB
            {
                settings.ClientId = clientId;
                _context.TokenLifetimeSettings.Add(settings);
                await _context.SaveChangesAsync();
            }

            return settings;
        }

        /// <summary>
        /// Update settings
        /// </summary>
        public async Task UpdateSettingsAsync(string? clientId, TokenLifetimeSettings newSettings)
        {
            var settings = await _context.TokenLifetimeSettings
                .FirstOrDefaultAsync(s => s.ClientId == clientId);

            if (settings == null)
            {
                newSettings.ClientId = clientId;
                _context.TokenLifetimeSettings.Add(newSettings);
            }
            else
            {
                settings.AccessTokenLifetime = newSettings.AccessTokenLifetime;
                settings.IdentityTokenLifetime = newSettings.IdentityTokenLifetime;
                settings.RefreshTokenLifetime = newSettings.RefreshTokenLifetime;
                settings.AuthorizationCodeLifetime = newSettings.AuthorizationCodeLifetime;
                settings.DeviceCodeLifetime = newSettings.DeviceCodeLifetime;
                settings.AbsoluteRefreshTokenLifetime = newSettings.AbsoluteRefreshTokenLifetime;
                settings.UseRefreshTokenSliding = newSettings.UseRefreshTokenSliding;
                settings.AllowRememberMe = newSettings.AllowRememberMe;
                settings.RememberMeTokenLifetime = newSettings.RememberMeTokenLifetime;
                settings.UpdatedAt = DateTime.UtcNow;
                settings.UpdatedBy = newSettings.UpdatedBy;
            }

            await _context.SaveChangesAsync();

            // Clear cache
            _cache.Remove($"token_lifetime_{clientId ?? "global"}");

            _logger.LogInformation(
                "Updated token lifetime settings for client {ClientId}",
                clientId ?? "global");
        }

        /// <summary>
        /// Lấy access token lifetime (có xét remember me)
        /// </summary>
        public async Task<int> GetAccessTokenLifetimeAsync(string? clientId, bool rememberMe = false)
        {
            var settings = await GetSettingsAsync(clientId);

            if (rememberMe && settings.AllowRememberMe && settings.RememberMeTokenLifetime.HasValue)
            {
                return settings.RememberMeTokenLifetime.Value;
            }

            return settings.AccessTokenLifetime;
        }

        /// <summary>
        /// Lấy refresh token lifetime
        /// </summary>
        public async Task<int> GetRefreshTokenLifetimeAsync(string? clientId)
        {
            var settings = await GetSettingsAsync(clientId);
            return settings.RefreshTokenLifetime;
        }
    }
}
