namespace Domain.Entities.Bussiness
{
    public class TokenLifetimeSettings
    {
        public int Id { get; set; }

        /// <summary>
        /// Client ID (null = global default)
        /// </summary>
        public string? ClientId { get; set; }

        /// <summary>
        /// Access Token lifetime (giây)
        /// </summary>
        public int AccessTokenLifetime { get; set; } = 3600; // 1 hour

        /// <summary>
        /// Identity Token lifetime (giây)
        /// </summary>
        public int IdentityTokenLifetime { get; set; } = 3600; // 1 hour

        /// <summary>
        /// Refresh Token lifetime (giây)
        /// </summary>
        public int RefreshTokenLifetime { get; set; } = 2592000; // 30 days

        /// <summary>
        /// Authorization Code lifetime (giây)
        /// </summary>
        public int AuthorizationCodeLifetime { get; set; } = 600; // 10 minutes

        /// <summary>
        /// Device Code lifetime (giây)
        /// </summary>
        public int DeviceCodeLifetime { get; set; } = 300; // 5 minutes

        /// <summary>
        /// Absolute Refresh Token lifetime (giây)
        /// null = không giới hạn
        /// </summary>
        public int? AbsoluteRefreshTokenLifetime { get; set; } = 7776000; // 90 days

        /// <summary>
        /// Sliding Refresh Token lifetime
        /// </summary>
        public bool UseRefreshTokenSliding { get; set; } = true;

        /// <summary>
        /// Có cho phép Remember Me (tăng thời gian token)
        /// </summary>
        public bool AllowRememberMe { get; set; } = true;

        /// <summary>
        /// Remember Me token lifetime (giây)
        /// </summary>
        public int? RememberMeTokenLifetime { get; set; } = 2592000; // 30 days

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }
}
