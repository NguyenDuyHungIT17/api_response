using Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
    {
        public void Configure(EntityTypeBuilder<UserRole> builder)
        {
            builder.ToTable("tbSysUserRole");
            builder.HasKey(u => new { u.UserId, u.RoleId });

            builder.HasOne(ur => ur.User)
                  .WithMany(u => u.UserRoles)
                  .HasForeignKey(ur => ur.UserId)
                  .IsRequired()
                  .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(ur => ur.Role)
                  .WithMany(r => r.UserRoles)
                  .HasForeignKey(ur => ur.RoleId)
                  .IsRequired()
                  .OnDelete(DeleteBehavior.Cascade);

            builder.Property(ur => ur.AssignedAt).IsRequired();

            //builder.HasData(new
            //{
            //    UserId = 1,
            //    RoleId = 1,
            //    AssignedAt = new DateTime(2025, 01, 01, 0, 0, 0, DateTimeKind.Utc)
            //});
        }
    }
}
