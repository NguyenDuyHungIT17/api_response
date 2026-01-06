namespace Domain.Entities.Identity
{
    public class UserSession
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string RefreshTokenId { get; set; } = string.Empty;
        public string DeviceName { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string UserAgent { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiresAt { get; set; }
        public bool IsActive { get; set; } = true;
        public virtual User User { get; set; } = null!;
    }
}
