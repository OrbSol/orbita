using Orbita.Core.Enums;

namespace Orbita.Core.Entities;

public class PlanModelAllowance
{
    public int Id { get; set; }
    public int PlanId { get; set; }
    public TranslationProvider Provider { get; set; }
    public bool IsAllowed { get; set; }
    public int Priority { get; set; }
    public long? MonthlyCharacterCap { get; set; }

    public Plan Plan { get; set; } = null!;
}
