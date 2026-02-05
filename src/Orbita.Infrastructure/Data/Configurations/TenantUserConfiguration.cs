using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class TenantUserConfiguration : IEntityTypeConfiguration<TenantUser>
{
    public void Configure(EntityTypeBuilder<TenantUser> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.DiscordUserId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(t => t.Username).HasMaxLength(200).IsRequired();
        builder.Property(t => t.AvatarUrl).HasMaxLength(500);

        builder.Property(t => t.JoinedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(t => t.Tenant)
            .WithMany(t => t.TenantUsers)
            .HasForeignKey(t => t.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
