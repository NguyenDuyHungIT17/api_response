using Domain.Entities.Identity;
using IdentityServer.Application.Interfaces;
using Infrastructure.Services;

namespace IdentityServer.Infrastructure.Services
{
    public class DefaultPasswordService : IDefaultPasswordService
    {
        private readonly IdentityPolicyService _identitySettings;
        private readonly IConfiguration _configuration;

        public DefaultPasswordService(
            IdentityPolicyService identitySettings,
            IConfiguration configuration)
        {
            _identitySettings = identitySettings;
            _configuration = configuration;
        }

        public async Task<string> GenerateDefaultPasswordAsync(User user)
        {
            var settings = await _identitySettings.GetSettingsAsync();

            return settings.DefaultPasswordFixedValue;            
        }

        /// <summary>
        /// Lấy lại password mặc định (để reset)
        /// </summary>
        public async Task<string> GetDefaultPasswordAsync(User user)
        {
            // Giống GenerateDefaultPasswordAsync vì password được gen theo rule
            return await GenerateDefaultPasswordAsync(user);
        }

        /// <summary>
        /// Check xem password có phải là default không
        /// </summary>
        public bool ValidateDefaultPassword(string password, User user)
        {
            var defaultPassword = GetDefaultPasswordAsync(user).Result;
            return password == defaultPassword;
        }
    }
}
