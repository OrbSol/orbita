using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.DiscordGuildId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.HasIndex(t => t.DiscordGuildId).IsUnique();

        builder.Property(t => t.GuildName).HasMaxLength(200).IsRequired();
        builder.Property(t => t.GuildIconUrl).HasMaxLength(500);

        builder.Property(t => t.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        builder.Property(t => t.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
    }
}
