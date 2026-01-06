using OpenIddict.EntityFrameworkCore.Models;

namespace Domain.Entities.OpenIddict
{
    public class CustomScope : OpenIddictEntityFrameworkCoreScope<int>
    {
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsDefault { get; set; } = false;
    }
}
