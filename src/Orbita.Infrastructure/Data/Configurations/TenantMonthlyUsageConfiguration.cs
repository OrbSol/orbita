using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;

namespace Orbita.Infrastructure.Data.Configurations;

public class TenantMonthlyUsageConfiguration : IEntityTypeConfiguration<TenantMonthlyUsage>
{
    public void Configure(EntityTypeBuilder<TenantMonthlyUsage> builder)
    {
        builder.HasKey(t => t.Id);

        builder.HasIndex(t => new { t.TenantId, t.Year, t.Month }).IsUnique();

        builder.HasOne(t => t.Tenant)
            .WithMany(t => t.MonthlyUsages)
            .HasForeignKey(t => t.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
