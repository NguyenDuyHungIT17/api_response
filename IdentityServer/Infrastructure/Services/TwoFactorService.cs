using Domain.Entities.Identity;
using IdentityServer.Application.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Distributed;

namespace IdentityServer.Infrastructure.Services
{
    public class TwoFactorService : ITwoFactorService
    {
        private readonly UserManager<User> _userManager;
        private readonly IDistributedCache _cache;
        private readonly ILogger<TwoFactorService> _logger;

        private const int MaxAttempts = 5;
        private const int LockoutMinutes = 15;

        public TwoFactorService(
            UserManager<User> userManager,
            IDistributedCache cache,
            ILogger<TwoFactorService> logger)
        {
            _userManager = userManager;
            _cache = cache;
            _logger = logger;
        }

        public async Task<bool> VerifyTwoFactorCodeAsync(string userId, string code)
        {
            // 1. Get user
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return false;
            }

            // 2. Check if code already used (replay protection)
            if (await IsCodeAlreadyUsedAsync(userId, code))
            {
                _logger.LogWarning("Code reuse attempt for user {UserId}", userId);
                return false;
            }

            // 3. Check failed attempts
            var failedAttempts = await GetFailedAttemptsAsync(userId);
            if (failedAttempts >= MaxAttempts)
            {
                _logger.LogWarning("User {UserId} locked out from 2FA", userId);
                return false;
            }

            // 4. Verify code với Authenticator provider
            var isValid = await _userManager.VerifyTwoFactorTokenAsync(
                user,
                _userManager.Options.Tokens.AuthenticatorTokenProvider,
                code);

            if (isValid)
            {
                // SUCCESS
                await ResetFailedAttemptsAsync(userId);
                await MarkCodeAsUsedAsync(userId, code);

                _logger.LogInformation("2FA verified for user {UserId}", userId);
                return true;
            }
            else
            {
                // FAILED
                await IncrementFailedAttemptsAsync(userId);

                _logger.LogWarning("Invalid 2FA code for user {UserId}", userId);
                return false;
            }
        }

        public async Task<int> GetRemainingAttemptsAsync(string userId)
        {
            var failed = await GetFailedAttemptsAsync(userId);
            return Math.Max(0, MaxAttempts - failed);
        }

        private async Task<int> GetFailedAttemptsAsync(string userId)
        {
            var key = $"2fa_failed:{userId}";
            var value = await _cache.GetStringAsync(key);
            return string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
        }

        private async Task IncrementFailedAttemptsAsync(string userId)
        {
            var key = $"2fa_failed:{userId}";
            var attempts = await GetFailedAttemptsAsync(userId) + 1;

            await _cache.SetStringAsync(
                key,
                attempts.ToString(),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(LockoutMinutes)
                });
        }

        private async Task ResetFailedAttemptsAsync(string userId)
        {
            var key = $"2fa_failed:{userId}";
            await _cache.RemoveAsync(key);
        }

        private async Task<bool> IsCodeAlreadyUsedAsync(string userId, string code)
        {
            var key = $"2fa_used:{userId}:{code}";
            var exists = await _cache.GetStringAsync(key);
            return !string.IsNullOrEmpty(exists);
        }

        private async Task MarkCodeAsUsedAsync(string userId, string code)
        {
            var key = $"2fa_used:{userId}:{code}";

            // TOTP code valid trong 30s, lưu 90s để chắc chắn
            await _cache.SetStringAsync(
                key,
                "1",
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(90)
                });
        }
    }
}
