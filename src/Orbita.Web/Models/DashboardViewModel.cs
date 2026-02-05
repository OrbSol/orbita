using Orbita.Core.Enums;

namespace Orbita.Web.Models;

public class DashboardViewModel
{
    public string GuildName { get; set; } = string.Empty;
    public string PlanName { get; set; } = "Free";
    public PlanTier PlanTier { get; set; }
    public long MonthlyCharacterLimit { get; set; }
    public long CharactersUsedThisMonth { get; set; }
    public long CharactersRemainingThisMonth { get; set; }
    public long CreditBalance { get; set; }
    public int TranslationCountThisMonth { get; set; }
    public int QuotaPercentUsed => MonthlyCharacterLimit > 0
        ? (int)(CharactersUsedThisMonth * 100 / MonthlyCharacterLimit)
        : 0;
}
