using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Infrastructure.Data.Converters;

namespace Orbita.Infrastructure.Data.Configurations;

public class AllowedAssignableRoleConfiguration : IEntityTypeConfiguration<AllowedAssignableRole>
{
    public void Configure(EntityTypeBuilder<AllowedAssignableRole> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.RoleId)
            .HasConversion(new DiscordSnowflakeConverter())
            .HasColumnType("decimal(20,0)");

        builder.Property(a => a.RoleName).HasMaxLength(200).IsRequired();

        builder.HasOne(a => a.GuildSettings)
            .WithMany(g => g.AllowedAssignableRoles)
            .HasForeignKey(a => a.GuildSettingsId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
