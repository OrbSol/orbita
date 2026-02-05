using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class LevelRewardConfiguration : IEntityTypeConfiguration<LevelReward>
{
    public void Configure(EntityTypeBuilder<LevelReward> builder)
    {
        builder.HasKey(l => l.Id);

        builder.Property(l => l.RoleId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(l => l.RoleName).HasMaxLength(100);
        builder.Property(l => l.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(l => new { l.GuildSettingsId, l.Level }).IsUnique();

        builder.HasOne(l => l.GuildSettings)
            .WithMany(g => g.LevelRewards)
            .HasForeignKey(l => l.GuildSettingsId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
