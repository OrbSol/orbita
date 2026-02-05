using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;

namespace Orbita.Infrastructure.Data.Configurations;

public class AutoModRuleConfiguration : IEntityTypeConfiguration<AutoModRule>
{
    public void Configure(EntityTypeBuilder<AutoModRule> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Pattern).HasMaxLength(500).IsRequired();
        builder.Property(a => a.Action).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Reason).HasMaxLength(500);
        builder.Property(a => a.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(a => a.GuildSettings)
            .WithMany(g => g.AutoModRules)
            .HasForeignKey(a => a.GuildSettingsId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
