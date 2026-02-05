namespace Orbita.Core.Entities;

public class TenantMonthlyUsage
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public long CharactersTranslated { get; set; }
    public int TranslationCount { get; set; }
    public long CharactersFromCredits { get; set; }
    public long CharactersFromPlan { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
