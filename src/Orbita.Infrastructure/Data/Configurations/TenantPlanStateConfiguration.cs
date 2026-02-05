using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;

namespace Orbita.Infrastructure.Data.Configurations;

public class TenantPlanStateConfiguration : IEntityTypeConfiguration<TenantPlanState>
{
    public void Configure(EntityTypeBuilder<TenantPlanState> builder)
    {
        builder.HasKey(t => t.Id);

        builder.HasOne(t => t.Tenant)
            .WithOne(t => t.PlanState)
            .HasForeignKey<TenantPlanState>(t => t.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(t => t.Plan)
            .WithMany()
            .HasForeignKey(t => t.PlanId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
