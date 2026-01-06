using Application.Responses;
using IdentityServer.Application.Interfaces;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace IdentityServer.Infrastructure.Services
{
    public class MfaTokenService : IMfaTokenService
    {
        private readonly IDistributedCache _cache;

        public MfaTokenService(IDistributedCache cache)
        {
            _cache = cache;
        }

        public async Task<string> GenerateMfaTokenAsync(string userId, string clientId, string scope)
        {
            // Generate token
            var mfaToken = Convert.ToBase64String(Guid.NewGuid().ToByteArray());

            // Create data
            var data = new MfaTokenData
            {
                UserId = userId,
                ClientId = clientId,
                Scope = scope
            };

            // Store in cache (5 phút expiry)
            await _cache.SetStringAsync(
                $"mfa:{mfaToken}",
                JsonSerializer.Serialize(data),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
                });

            return mfaToken;
        }

        public async Task<MfaTokenData> ValidateMfaTokenAsync(string mfaToken)
        {
            var json = await _cache.GetStringAsync($"mfa:{mfaToken}");

            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<MfaTokenData>(json);
        }

        public async Task InvalidateMfaTokenAsync(string mfaToken)
        {
            await _cache.RemoveAsync($"mfa:{mfaToken}");
        }
    }
}
