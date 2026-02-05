using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;

namespace Orbita.Infrastructure.Data.Configurations;

public class CreditPackPurchaseConfiguration : IEntityTypeConfiguration<CreditPackPurchase>
{
    public void Configure(EntityTypeBuilder<CreditPackPurchase> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Provider).HasConversion<string>().HasMaxLength(50);
        builder.Property(c => c.PriceUsd).HasColumnType("decimal(10,2)");
        builder.Property(c => c.StripePaymentIntentId).HasMaxLength(200);

        builder.Property(c => c.PurchasedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(c => c.Tenant)
            .WithMany()
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
