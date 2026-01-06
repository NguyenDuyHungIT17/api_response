using Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class RoleClaimConfiguration : IEntityTypeConfiguration<RoleClaim>
    {
        public void Configure(EntityTypeBuilder<RoleClaim> builder)
        {
            builder.ToTable("tbSysRoleClaim");
            builder.HasKey(u => u.Id);

            builder.HasOne(ur => ur.Role)
                  .WithMany(r => r.RoleClaims)
                  .HasForeignKey(ur => ur.RoleId)
                  .IsRequired()
                  .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
