using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class StarboardEntryConfiguration : IEntityTypeConfiguration<StarboardEntry>
{
    public void Configure(EntityTypeBuilder<StarboardEntry> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.OriginalMessageId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(s => s.StarboardMessageId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(s => s.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(s => new { s.GuildSettingsId, s.OriginalMessageId }).IsUnique();

        builder.HasOne(s => s.GuildSettings)
            .WithMany(g => g.StarboardEntries)
            .HasForeignKey(s => s.GuildSettingsId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
