using Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
    {
        public void Configure(EntityTypeBuilder<UserSession> builder)
        {
            builder.ToTable("tbSysUserSession");
            builder.HasKey(u => u.Id);

            builder.Property(s => s.RefreshTokenId).IsRequired().HasMaxLength(100);
            builder.Property(s => s.IpAddress).HasMaxLength(45);
            builder.Property(s => s.DeviceName).HasMaxLength(200);
            builder.Property(s => s.UserAgent).HasMaxLength(500);

            builder.HasOne(s => s.User)
                  .WithMany(u => u.UserSessions)
                  .HasForeignKey(s => s.UserId);

            builder.HasIndex(s => s.RefreshTokenId).IsUnique();
            builder.HasIndex(s => new { s.UserId, s.IsActive });
        }
    }
}
