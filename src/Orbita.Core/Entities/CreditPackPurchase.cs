using Orbita.Core.Enums;

namespace Orbita.Core.Entities;

public class CreditPackPurchase
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public TranslationProvider Provider { get; set; }
    public long CharacterAmount { get; set; }
    public decimal PriceUsd { get; set; }
    public string? StripePaymentIntentId { get; set; }
    public DateTime PurchasedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
