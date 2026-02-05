using Orbita.Core.Entities;
using Orbita.Core.Enums;

namespace Orbita.Core.Extensions;

public static class TenantPlanExtensions
{
    public static PlanTier GetTranslationTier(this Tenant tenant)
    {
        var sub = tenant.Subscriptions
            .FirstOrDefault(s => s.Plan?.Category == PlanCategory.Translation
                && s.Status == SubscriptionStatus.Active);
        return sub?.Plan?.Tier ?? PlanTier.Free;
    }

    public static PlanTier GetBotTier(this Tenant tenant)
    {
        var sub = tenant.Subscriptions
            .FirstOrDefault(s => s.Plan?.Category == PlanCategory.BotFeatures
                && s.Status == SubscriptionStatus.Active);
        return sub?.Plan?.Tier ?? PlanTier.Free;
    }

    public static bool HasModule(this Tenant tenant, FeatureModule module)
    {
        // Pro (Elite) tier gets all modules automatically
        if (tenant.GetBotTier() >= PlanTier.Elite)
            return true;

        return tenant.ModuleSelections.Any(ms => ms.Module == module);
    }

    public static List<FeatureModule> GetActiveModules(this Tenant tenant)
    {
        if (tenant.GetBotTier() >= PlanTier.Elite)
            return [FeatureModule.Community, FeatureModule.Moderation, FeatureModule.Engagement, FeatureModule.Analytics];

        return tenant.ModuleSelections.Select(ms => ms.Module).ToList();
    }
}
