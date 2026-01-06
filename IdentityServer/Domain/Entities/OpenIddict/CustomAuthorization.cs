using OpenIddict.EntityFrameworkCore.Models;

namespace Domain.Entities.OpenIddict
{
    public class CustomAuthorization : OpenIddictEntityFrameworkCoreAuthorization<int, CustomApplication, CustomToken>
    {
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
