using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;

namespace Orbita.Infrastructure.Data.Configurations;

public class TenantModuleSelectionConfiguration : IEntityTypeConfiguration<TenantModuleSelection>
{
    public void Configure(EntityTypeBuilder<TenantModuleSelection> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Module).HasConversion<string>().HasMaxLength(50);

        builder.HasIndex(t => new { t.TenantId, t.Module }).IsUnique();

        builder.HasOne(t => t.Tenant)
            .WithMany(t => t.ModuleSelections)
            .HasForeignKey(t => t.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
