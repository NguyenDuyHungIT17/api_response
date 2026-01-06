using Domain.Entities.Bussiness;
using System.Net;

namespace Application.Interfaces
{
    public interface IIpWhitelistService
    {
        Task<bool> IsClientIpAllowedAsync(string? clientId, IPAddress ipAddress);
        Task<bool> IsIpWhitelistedAsync(string? clientId, IPAddress ipAddress);
        Task<bool> IsIpBlacklistedAsync(IPAddress ipAddress);
        Task AddWhitelistAsync(string? clientId, string ipAddress, string? description = null);
        Task AddBlacklistAsync(string ipAddress, string? description = null);
        Task RemoveRuleAsync(int ruleId);
        Task<List<ClientIpRule>> GetRulesAsync(string? clientId = null);
    }
}
