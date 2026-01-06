namespace Domain.Entities.Bussiness
{
    public class ClientIpRule
    {
        public int Id { get; set; }

        /// <summary>
        /// Client ID (nullable = áp dụng cho tất cả clients)
        /// </summary>
        public string? ClientId { get; set; }

        /// <summary>
        /// IP Address hoặc CIDR (vd: 192.168.1.100 hoặc 192.168.1.0/24)
        /// </summary>
        public string IpAddress { get; set; } = string.Empty;

        /// <summary>
        /// Whitelist hoặc Blacklist
        /// </summary>
        public IpRuleType RuleType { get; set; }

        /// <summary>
        /// Mô tả rule
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Có enable không
        /// </summary>
        public bool IsEnabled { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiresAt { get; set; }
    }

    public enum IpRuleType
    {
        Whitelist = 1,
        Blacklist = 2
    }
}
