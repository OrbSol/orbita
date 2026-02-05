using Orbita.Core.Enums;

namespace Orbita.Web.Models;

public class BillingViewModel
{
    public string GuildName { get; set; } = string.Empty;
    public string CurrentPlanName { get; set; } = string.Empty;
    public PlanTier CurrentTier { get; set; }
    public SubscriptionStatus? SubscriptionStatus { get; set; }

    // Dual-category fields
    public string TranslationPlanName { get; set; } = "Free";
    public PlanTier TranslationTier { get; set; }
    public SubscriptionStatus? TranslationStatus { get; set; }
    public string BotPlanName { get; set; } = "None";
    public PlanTier BotTier { get; set; }
    public SubscriptionStatus? BotStatus { get; set; }

    public long CharactersUsedThisMonth { get; set; }
    public long CharactersRemainingThisMonth { get; set; }
    public long MonthlyCharacterLimit { get; set; }
    public long AzureCredits { get; set; }
    public long GoogleCredits { get; set; }
    public long DeepLCredits { get; set; }
    public long GenericCredits { get; set; }
    public bool HasStripeSubscription { get; set; }
    public List<PlanOptionViewModel> Plans { get; set; } = [];
    public List<PlanOptionViewModel> TranslationPlans { get; set; } = [];
    public List<PlanOptionViewModel> BotPlans { get; set; } = [];
    public List<CreditPackOption> CreditPacks { get; set; } = [];
    public List<CreditPurchaseHistoryItem> PurchaseHistory { get; set; } = [];
}

public class PlanOptionViewModel
{
    public int PlanId { get; set; }
    public string Name { get; set; } = string.Empty;
    public PlanTier Tier { get; set; }
    public decimal MonthlyPriceUsd { get; set; }
    public long MonthlyCharacterLimit { get; set; }
    public int MaxModules { get; set; }
    public bool SupportsAutoRouting { get; set; }
    public bool SupportsFallback { get; set; }
    public bool IsCurrent { get; set; }
    public List<string> ProviderNames { get; set; } = [];
    public List<string> ProviderCaps { get; set; } = [];
}

public class CreditPackOption
{
    public TranslationProvider Provider { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public long CharacterAmount { get; set; }
    public decimal PriceUsd { get; set; }
    public string Label { get; set; } = string.Empty;
}

public class CreditPurchaseHistoryItem
{
    public TranslationProvider Provider { get; set; }
    public long CharacterAmount { get; set; }
    public decimal PriceUsd { get; set; }
    public DateTime PurchasedAt { get; set; }
}
