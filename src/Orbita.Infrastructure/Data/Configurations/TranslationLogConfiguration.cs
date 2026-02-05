using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class TranslationLogConfiguration : IEntityTypeConfiguration<TranslationLog>
{
    public void Configure(EntityTypeBuilder<TranslationLog> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.DiscordGuildId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(t => t.DiscordChannelId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(t => t.DiscordUserId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(t => t.SourceLanguage).HasMaxLength(10).IsRequired();
        builder.Property(t => t.TargetLanguage).HasMaxLength(10).IsRequired();
        builder.Property(t => t.ProviderUsed).HasMaxLength(50).IsRequired();
        builder.Property(t => t.ErrorMessage).HasMaxLength(2000);

        builder.Property(t => t.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(t => t.Tenant)
            .WithMany()
            .HasForeignKey(t => t.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
