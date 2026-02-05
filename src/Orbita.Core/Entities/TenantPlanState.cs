namespace Orbita.Core.Entities;

public class TenantPlanState
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public int PlanId { get; set; }
    public long CharactersUsedThisMonth { get; set; }
    public long CharactersRemainingThisMonth { get; set; }
    public DateTime MonthResetDate { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public Plan Plan { get; set; } = null!;
}
