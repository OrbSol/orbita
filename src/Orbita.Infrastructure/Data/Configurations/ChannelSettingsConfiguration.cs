using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class ChannelSettingsConfiguration : IEntityTypeConfiguration<ChannelSettings>
{
    public void Configure(EntityTypeBuilder<ChannelSettings> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.DiscordChannelId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.HasOne(c => c.GuildSettings)
            .WithMany(g => g.ChannelSettings)
            .HasForeignKey(c => c.GuildSettingsId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
