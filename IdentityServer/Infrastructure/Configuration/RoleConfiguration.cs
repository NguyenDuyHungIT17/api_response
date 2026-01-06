using Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class RoleConfiguration : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder)
        {
            builder.ToTable("tbSysRole");
            builder.HasKey(u => u.Id);

            builder.Property(r => r.Description).HasMaxLength(500);
            builder.Property(r => r.Permissions)
                  .HasConversion(
                      v => v != null ? string.Join(',', v) : null,
                      v => v != null ? v.Split(',', StringSplitOptions.RemoveEmptyEntries) 
                      : Array.Empty<string>()).Metadata.SetValueComparer(new ValueComparer<string[]>(
                        (c1, c2) => c1.SequenceEqual(c2),
                        c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
                        c => c.ToArray()));

            builder.HasData(
                new Role
                {
                    Id = 1,
                    Name = "Administrator",
                    NormalizedName = "ADMINISTRATOR",
                    Description = "Full system access",
                    IsSystemRole = true,
                    CreatedAt = new DateTime(2025, 01, 01, 0, 0, 0, DateTimeKind.Utc),
                    Permissions = new[] { "admin:full", "users:manage", "roles:manage", "apps:manage" }
                },
                new Role
                {
                    Id = 2,
                    Name = "User",
                    NormalizedName = "USER",
                    Description = "Standard user access",
                    IsSystemRole = true,
                    CreatedAt = new DateTime(2025, 01, 01, 0, 0, 0, DateTimeKind.Utc),
                    Permissions = new[] { "profile:read", "profile:write" }
                },
                new Role
                {
                    Id = 3,
                    Name = "Service",
                    NormalizedName = "SERVICE",
                    Description = "Service account access",
                    IsSystemRole = true,
                    CreatedAt = new DateTime(2025, 01, 01, 0, 0, 0, DateTimeKind.Utc),
                    Permissions = new[] { "api:read", "api:write" }
                }
            );
        }
    }
}
