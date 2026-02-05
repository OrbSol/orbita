using Orbita.Core.Enums;

namespace Orbita.Core.Entities;

public class Plan
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public PlanTier Tier { get; set; }
    public PlanCategory Category { get; set; }
    public int MaxModules { get; set; }
    public long MonthlyCharacterLimit { get; set; }
    public bool SupportsAutoRouting { get; set; }
    public bool SupportsFallback { get; set; }
    public decimal MonthlyPriceUsd { get; set; }
    public string? StripePriceId { get; set; }
    public bool IsActive { get; set; }

    public ICollection<PlanModelAllowance> ModelAllowances { get; set; } = [];
}
