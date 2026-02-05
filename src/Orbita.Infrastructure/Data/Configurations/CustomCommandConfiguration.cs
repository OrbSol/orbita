using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class CustomCommandConfiguration : IEntityTypeConfiguration<CustomCommand>
{
    public void Configure(EntityTypeBuilder<CustomCommand> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Trigger).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Response).HasMaxLength(2000).IsRequired();

        builder.Property(c => c.RequiredRoleId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(c => c.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(c => new { c.GuildSettingsId, c.Trigger }).IsUnique();

        builder.HasOne(c => c.GuildSettings)
            .WithMany(g => g.CustomCommands)
            .HasForeignKey(c => c.GuildSettingsId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
