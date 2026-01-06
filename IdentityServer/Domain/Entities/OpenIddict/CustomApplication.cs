using OpenIddict.EntityFrameworkCore.Models;

namespace Domain.Entities.OpenIddict
{
    public class CustomApplication : OpenIddictEntityFrameworkCoreApplication<int, CustomAuthorization, CustomToken>
    {
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public int? CreatedBy { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
