using Domain.Entities.AuditLog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.ToTable("tbSysAuditLog");
            builder.HasKey(u => u.Id);

            builder.Property(u => u.Action).IsRequired().HasMaxLength(100);
            builder.Property(u => u.Resource).IsRequired().HasMaxLength(200);
            builder.Property(u => u.Details).HasMaxLength(1000);
            builder.Property(u => u.IpAddress).HasMaxLength(45);
            builder.Property(u => u.UserAgent).HasMaxLength(500);
            builder.Property(u => u.Severity).IsRequired().HasMaxLength(20);

        }
    }
}
