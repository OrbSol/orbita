using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;

namespace Orbita.Infrastructure.Data.Configurations;

public class TranslationVoteConfiguration : IEntityTypeConfiguration<TranslationVote>
{
    public void Configure(EntityTypeBuilder<TranslationVote> builder)
    {
        builder.HasKey(v => v.Id);

        builder.HasOne(v => v.TranslationLog)
            .WithMany()
            .HasForeignKey(v => v.TranslationLogId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(v => new { v.TranslationLogId, v.DiscordUserId })
            .IsUnique();
    }
}
