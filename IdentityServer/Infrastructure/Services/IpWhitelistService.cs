using Application.Interfaces;
using Domain.Entities.Bussiness;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services
{
    public class IpWhitelistService : IIpWhitelistService
    {
        private readonly IdentityServerDbContext _context;
        private readonly ILogger<IpWhitelistService> _logger;

        public IpWhitelistService(
            IdentityServerDbContext context,
            ILogger<IpWhitelistService> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Kiểm tra IP có được phép cho client không
        /// </summary>
        public async Task<bool> IsClientIpAllowedAsync(string? clientId, IPAddress ipAddress)
        {
            try
            {
                // 1. Kiểm tra Blacklist TOÀN CỤC trước (ưu tiên cao nhất)
                if (await IsIpBlacklistedAsync(ipAddress))
                {
                    _logger.LogWarning(
                        "IP {IpAddress} is blacklisted globally",
                        ipAddress);
                    return false;
                }

                // 2. Lấy whitelist rules cho client này
                var whitelistRules = await _context.ClientIpRules
                    .Where(r => r.RuleType == IpRuleType.Whitelist &&
                               r.IsEnabled &&
                               (r.ExpiresAt == null || r.ExpiresAt > DateTime.UtcNow))
                    .Where(r => r.ClientId == clientId || r.ClientId == null) // Client-specific hoặc global
                    .ToListAsync();

                // 3. Nếu KHÔNG có whitelist rules → Cho phép tất cả
                if (!whitelistRules.Any())
                {
                    return true;
                }

                // 4. Kiểm tra IP có trong whitelist không
                foreach (var rule in whitelistRules)
                {
                    if (IsIpInRange(ipAddress, rule.IpAddress))
                    {
                        _logger.LogInformation(
                            "IP {IpAddress} allowed by whitelist rule {RuleId} for client {ClientId}",
                            ipAddress, rule.Id, clientId);
                        return true;
                    }
                }

                // 5. Có whitelist nhưng IP không trong danh sách → Từ chối
                _logger.LogWarning(
                    "IP {IpAddress} not in whitelist for client {ClientId}",
                    ipAddress, clientId);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error checking IP whitelist for {IpAddress} and client {ClientId}",
                    ipAddress, clientId);

                // Mặc định cho phép nếu có lỗi (hoặc return false để an toàn hơn)
                return true;
            }
        }

        /// <summary>
        /// Kiểm tra IP có trong whitelist không
        /// </summary>
        public async Task<bool> IsIpWhitelistedAsync(string? clientId, IPAddress ipAddress)
        {
            var rules = await _context.ClientIpRules
                .Where(r => r.RuleType == IpRuleType.Whitelist &&
                           r.IsEnabled &&
                           (r.ExpiresAt == null || r.ExpiresAt > DateTime.UtcNow))
                .Where(r => r.ClientId == clientId || r.ClientId == null)
                .ToListAsync();

            return rules.Any(rule => IsIpInRange(ipAddress, rule.IpAddress));
        }

        /// <summary>
        /// Kiểm tra IP có trong blacklist không
        /// </summary>
        public async Task<bool> IsIpBlacklistedAsync(IPAddress ipAddress)
        {
            var blacklistRules = await _context.ClientIpRules
                .Where(r => r.RuleType == IpRuleType.Blacklist &&
                           r.IsEnabled &&
                           (r.ExpiresAt == null || r.ExpiresAt > DateTime.UtcNow))
                .ToListAsync();

            return blacklistRules.Any(rule => IsIpInRange(ipAddress, rule.IpAddress));
        }

        /// <summary>
        /// Thêm IP vào whitelist
        /// </summary>
        public async Task AddWhitelistAsync(string? clientId, string ipAddress, string? description = null)
        {
            var rule = new ClientIpRule
            {
                ClientId = clientId,
                IpAddress = ipAddress,
                RuleType = IpRuleType.Whitelist,
                Description = description,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.ClientIpRules.Add(rule);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Added IP {IpAddress} to whitelist for client {ClientId}",
                ipAddress, clientId);
        }

        /// <summary>
        /// Thêm IP vào blacklist (global)
        /// </summary>
        public async Task AddBlacklistAsync(string ipAddress, string? description = null)
        {
            var rule = new ClientIpRule
            {
                ClientId = null, // Global blacklist
                IpAddress = ipAddress,
                RuleType = IpRuleType.Blacklist,
                Description = description,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.ClientIpRules.Add(rule);
            await _context.SaveChangesAsync();

            _logger.LogWarning(
                "Added IP {IpAddress} to global blacklist",
                ipAddress);
        }

        /// <summary>
        /// Xóa rule
        /// </summary>
        public async Task RemoveRuleAsync(int ruleId)
        {
            var rule = await _context.ClientIpRules.FindAsync(ruleId);
            if (rule != null)
            {
                _context.ClientIpRules.Remove(rule);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Removed IP rule {RuleId}", ruleId);
            }
        }

        /// <summary>
        /// Lấy danh sách rules
        /// </summary>
        public async Task<List<ClientIpRule>> GetRulesAsync(string? clientId = null)
        {
            var query = _context.ClientIpRules.AsQueryable();

            if (clientId != null)
            {
                query = query.Where(r => r.ClientId == clientId || r.ClientId == null);
            }

            return await query
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        // ========================================
        // HELPER METHODS
        // ========================================

        /// <summary>
        /// Kiểm tra IP có trong range không (hỗ trợ CIDR notation)
        /// </summary>
        private bool IsIpInRange(IPAddress ipAddress, string ipRange)
        {
            try
            {
                // Trường hợp 1: IP đơn lẻ (192.168.1.100)
                if (!ipRange.Contains('/'))
                {
                    return IPAddress.Parse(ipRange).Equals(ipAddress);
                }

                // Trường hợp 2: CIDR notation (192.168.1.0/24)
                var parts = ipRange.Split('/');
                var baseAddress = IPAddress.Parse(parts[0]);
                var prefixLength = int.Parse(parts[1]);

                return IsInSubnet(ipAddress, baseAddress, prefixLength);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing IP range {IpRange}", ipRange);
                return false;
            }
        }

        /// <summary>
        /// Kiểm tra IP có trong subnet không (CIDR)
        /// </summary>
        private bool IsInSubnet(IPAddress address, IPAddress subnetAddress, int prefixLength)
        {
            if (address.AddressFamily != subnetAddress.AddressFamily)
                return false;

            var addressBytes = address.GetAddressBytes();
            var subnetBytes = subnetAddress.GetAddressBytes();

            var bits = prefixLength;
            for (int i = 0; i < addressBytes.Length; i++)
            {
                if (bits >= 8)
                {
                    if (addressBytes[i] != subnetBytes[i])
                        return false;
                    bits -= 8;
                }
                else if (bits > 0)
                {
                    var mask = (byte)(0xFF << (8 - bits));
                    if ((addressBytes[i] & mask) != (subnetBytes[i] & mask))
                        return false;
                    bits = 0;
                }
                else
                {
                    break;
                }
            }

            return true;
        }
    }
}
