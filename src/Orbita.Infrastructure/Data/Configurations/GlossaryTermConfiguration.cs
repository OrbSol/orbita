using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;

namespace Orbita.Infrastructure.Data.Configurations;

public class GlossaryTermConfiguration : IEntityTypeConfiguration<GlossaryTerm>
{
    public void Configure(EntityTypeBuilder<GlossaryTerm> builder)
    {
        builder.HasKey(g => g.Id);

        builder.Property(g => g.SourceTerm).HasMaxLength(500).IsRequired();
        builder.Property(g => g.TargetTerm).HasMaxLength(500).IsRequired();
        builder.Property(g => g.TargetLanguage).HasMaxLength(10).IsRequired();

        builder.HasOne(g => g.GuildSettings)
            .WithMany()
            .HasForeignKey(g => g.GuildSettingsId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(g => new { g.GuildSettingsId, g.SourceTerm, g.TargetLanguage });
    }
}
