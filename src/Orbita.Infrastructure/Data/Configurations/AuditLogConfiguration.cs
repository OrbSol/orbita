using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.DiscordUserId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(a => a.Action).HasConversion<string>().HasMaxLength(100);
        builder.Property(a => a.Details).HasColumnType("nvarchar(max)");

        builder.Property(a => a.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(a => a.Tenant)
            .WithMany()
            .HasForeignKey(a => a.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
