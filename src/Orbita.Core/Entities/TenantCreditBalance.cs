namespace Orbita.Core.Entities;

public class TenantCreditBalance
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public long RemainingCredits { get; set; }
    public long AzureCredits { get; set; }
    public long GoogleCredits { get; set; }
    public long DeepLCredits { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
