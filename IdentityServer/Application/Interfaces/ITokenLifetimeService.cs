using Domain.Entities.Bussiness;

namespace Application.Interfaces
{
    public interface ITokenLifetimeService
    {
        Task<TokenLifetimeSettings> GetSettingsAsync(string? clientId);
        Task<TokenLifetimeSettings> GetOrCreateDefaultAsync(string? clientId);
        Task UpdateSettingsAsync(string? clientId, TokenLifetimeSettings settings);
        Task<int> GetAccessTokenLifetimeAsync(string? clientId, bool rememberMe = false);
        Task<int> GetRefreshTokenLifetimeAsync(string? clientId);
    }
}
