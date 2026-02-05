using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class GuildSettingsConfiguration : IEntityTypeConfiguration<GuildSettings>
{
    public void Configure(EntityTypeBuilder<GuildSettings> builder)
    {
        builder.HasKey(g => g.Id);

        builder.Property(g => g.DiscordGuildId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(g => g.LogChannelId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(g => g.DefaultLanguageCode).HasMaxLength(10).IsRequired();
        builder.Property(g => g.PreferredProvider).HasConversion<string>().HasMaxLength(50);

        builder.Property(g => g.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

        // Welcome/Leave
        builder.Property(g => g.WelcomeChannelId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(g => g.WelcomeMessage).HasMaxLength(2000);
        builder.Property(g => g.LeaveMessage).HasMaxLength(2000);

        // Starboard
        builder.Property(g => g.StarboardChannelId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(g => g.StarboardThreshold).HasDefaultValue(3);
        builder.Property(g => g.StarboardEmoji).HasMaxLength(50).HasDefaultValue("\u2b50");

        // Leveling
        builder.Property(g => g.LevelUpChannelId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(g => g.XpPerMessage).HasDefaultValue(20);
        builder.Property(g => g.XpCooldownSeconds).HasDefaultValue(60);

        // Custom Commands
        builder.Property(g => g.CommandPrefix).HasMaxLength(10).HasDefaultValue("!");

        builder.HasOne(g => g.Tenant)
            .WithOne(t => t.GuildSettings)
            .HasForeignKey<GuildSettings>(g => g.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
