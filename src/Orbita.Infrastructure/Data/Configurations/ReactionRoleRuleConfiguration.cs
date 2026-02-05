using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class ReactionRoleRuleConfiguration : IEntityTypeConfiguration<ReactionRoleRule>
{
    public void Configure(EntityTypeBuilder<ReactionRoleRule> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.MessageId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(r => r.RoleId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(r => r.EmojiName).HasMaxLength(200).IsRequired();

        builder.HasOne(r => r.GuildSettings)
            .WithMany(g => g.ReactionRoleRules)
            .HasForeignKey(r => r.GuildSettingsId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
