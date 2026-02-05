using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;

namespace Orbita.Infrastructure.Data.Configurations;

public class TenantCreditBalanceConfiguration : IEntityTypeConfiguration<TenantCreditBalance>
{
    public void Configure(EntityTypeBuilder<TenantCreditBalance> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(t => t.Tenant)
            .WithOne(t => t.CreditBalance)
            .HasForeignKey<TenantCreditBalance>(t => t.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
