using Application.Interfaces;
using Domain.Entities.Identity;
using IdentityServer.Infrastructure.Helper;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OpenIddict.Server.AspNetCore;

namespace Infrastructure.Services
{
    public class IdentityPolicyService : IIdentityPolicyService
    {
        private readonly IdentityServerDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IMemoryCache _cache;
        private readonly ILogger<IdentityPolicyService> _logger;
        private const string CACHE_KEY = "identity_settings";

        public IdentityPolicyService(
            IdentityServerDbContext context,
            IMemoryCache cache,
            ILogger<IdentityPolicyService> logger,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// Lấy settings từ database (có cache)
        /// </summary>
        public async Task<IdentityPolicy> GetSettingsAsync()
        {
            // Check cache
            if (_cache.TryGetValue(CACHE_KEY, out IdentityPolicy? cachedSettings) &&
                cachedSettings != null)
            {
                return cachedSettings;
            }

            // Load from database
            var settings = await _context.IdentityPolicies.FirstOrDefaultAsync();

            // Nếu chưa có, tạo default
            if (settings == null)
            {
                settings = new IdentityPolicy();
                _context.IdentityPolicies.Add(settings);
                await _context.SaveChangesAsync();
            }

            // Cache 10 phút
            _cache.Set(CACHE_KEY, settings, TimeSpan.FromMinutes(10));

            return settings;
        }

        /// <summary>
        /// Update settings
        /// </summary>
        public async Task<IdentityPolicy> UpdateSettingsAsync(IdentityPolicy newSettings)
        {
            var result = _httpContextAccessor.GetUserId();
            var settings = await _context.IdentityPolicies.FirstOrDefaultAsync();

            if (settings == null)
            {
                _context.IdentityPolicies.Add(newSettings);
            }
            else
            {
                // Update all properties
                settings.PasswordRequireDigit = newSettings.PasswordRequireDigit;
                settings.PasswordRequireLowercase = newSettings.PasswordRequireLowercase;
                settings.PasswordRequireUppercase = newSettings.PasswordRequireUppercase;
                settings.PasswordRequireNonAlphanumeric = newSettings.PasswordRequireNonAlphanumeric;
                settings.PasswordRequiredLength = newSettings.PasswordRequiredLength;
                settings.PasswordRequiredUniqueChars = newSettings.PasswordRequiredUniqueChars;

                settings.LockoutDefaultLockoutMinutes = newSettings.LockoutDefaultLockoutMinutes;
                settings.LockoutMaxFailedAccessAttempts = newSettings.LockoutMaxFailedAccessAttempts;

                settings.UserRequireUniqueEmail = newSettings.UserRequireUniqueEmail;

                settings.SignInRequireConfirmedEmail = newSettings.SignInRequireConfirmedEmail;
                settings.SignInRequireConfirmedPhoneNumber = newSettings.SignInRequireConfirmedPhoneNumber;

                settings.UpdatedAt = DateTime.UtcNow;
                settings.UpdatedBy = newSettings.UpdatedBy;
            }

            await _context.SaveChangesAsync();

            // Clear cache
            _cache.Remove(CACHE_KEY);

            _logger.LogInformation("Identity settings updated");

            return settings;
        }      
    }
}
