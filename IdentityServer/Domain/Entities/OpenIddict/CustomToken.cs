using OpenIddict.EntityFrameworkCore.Models;

namespace Domain.Entities.OpenIddict
{
    public class CustomToken : OpenIddictEntityFrameworkCoreToken<int, CustomApplication, CustomAuthorization>
    {
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
    }
}
