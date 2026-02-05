using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Infrastructure.Data;

namespace Orbita.Tests.Helpers;

public static class TestDataSeeder
{
    public static Plan SeedFreePlan(OrbitaDbContext db)
    {
        var plan = new Plan
        {
            Name = "Free",
            Tier = PlanTier.Free,
            Category = PlanCategory.Translation,
            MaxModules = 0,
            MonthlyCharacterLimit = 50_000,
            MonthlyPriceUsd = 0m,
            SupportsAutoRouting = false,
            SupportsFallback = false,
            IsActive = true
        };
        db.Plans.Add(plan);
        db.SaveChanges();

        db.PlanModelAllowances.Add(new PlanModelAllowance
        {
            PlanId = plan.Id,
            Provider = TranslationProvider.AzureTranslator,
            IsAllowed = true,
            Priority = 1,
            MonthlyCharacterCap = 50_000
        });
        db.SaveChanges();

        // Reload with allowances
        return db.Plans.Include(p => p.ModelAllowances).First(p => p.Id == plan.Id);
    }

    public static Plan SeedProPlan(OrbitaDbContext db)
    {
        var plan = new Plan
        {
            Name = "Pro",
            Tier = PlanTier.Pro,
            Category = PlanCategory.Translation,
            MaxModules = 0,
            MonthlyCharacterLimit = 500_000,
            MonthlyPriceUsd = 14.99m,
            SupportsAutoRouting = true,
            SupportsFallback = true,
            IsActive = true
        };
        db.Plans.Add(plan);
        db.SaveChanges();

        db.PlanModelAllowances.AddRange(
            new PlanModelAllowance
            {
                PlanId = plan.Id,
                Provider = TranslationProvider.AzureTranslator,
                IsAllowed = true,
                Priority = 1
            },
            new PlanModelAllowance
            {
                PlanId = plan.Id,
                Provider = TranslationProvider.GoogleCloudTranslate,
                IsAllowed = true,
                Priority = 2
            },
            new PlanModelAllowance
            {
                PlanId = plan.Id,
                Provider = TranslationProvider.DeepL,
                IsAllowed = true,
                Priority = 3
            });
        db.SaveChanges();

        return db.Plans.Include(p => p.ModelAllowances).First(p => p.Id == plan.Id);
    }

    public static (Tenant Tenant, TenantSubscription Subscription, TenantPlanState PlanState, TenantCreditBalance Credits)
        SeedTenantWithPlan(OrbitaDbContext db, Plan plan, ulong guildId = 1)
    {
        var tenant = new Tenant
        {
            DiscordGuildId = guildId,
            GuildName = "Test Guild",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Tenants.Add(tenant);
        db.SaveChanges();

        var subscription = new TenantSubscription
        {
            TenantId = tenant.Id,
            PlanId = plan.Id,
            Status = SubscriptionStatus.Active,
            CurrentPeriodStart = DateTime.UtcNow.AddDays(-15),
            CurrentPeriodEnd = DateTime.UtcNow.AddDays(15),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.TenantSubscriptions.Add(subscription);

        var planState = new TenantPlanState
        {
            TenantId = tenant.Id,
            PlanId = plan.Id,
            CharactersUsedThisMonth = 0,
            CharactersRemainingThisMonth = plan.MonthlyCharacterLimit,
            MonthResetDate = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).AddMonths(1)
        };
        db.TenantPlanStates.Add(planState);

        var credits = new TenantCreditBalance
        {
            TenantId = tenant.Id,
            RemainingCredits = 0,
            AzureCredits = 0,
            GoogleCredits = 0,
            DeepLCredits = 0,
            UpdatedAt = DateTime.UtcNow
        };
        db.TenantCreditBalances.Add(credits);

        db.SaveChanges();
        return (tenant, subscription, planState, credits);
    }

    public static Plan SeedBasicPlan(OrbitaDbContext db)
    {
        var plan = new Plan
        {
            Name = "Basic",
            Tier = PlanTier.Basic,
            Category = PlanCategory.Translation,
            MaxModules = 0,
            MonthlyCharacterLimit = 100_000,
            MonthlyPriceUsd = 3.99m,
            SupportsAutoRouting = false,
            SupportsFallback = false,
            IsActive = true
        };
        db.Plans.Add(plan);
        db.SaveChanges();
        db.PlanModelAllowances.Add(new PlanModelAllowance
        {
            PlanId = plan.Id,
            Provider = TranslationProvider.AzureTranslator,
            IsAllowed = true,
            Priority = 1,
            MonthlyCharacterCap = 100_000
        });
        db.SaveChanges();
        return db.Plans.Include(p => p.ModelAllowances).First(p => p.Id == plan.Id);
    }

    public static Plan SeedElitePlan(OrbitaDbContext db)
    {
        var plan = new Plan
        {
            Name = "Elite",
            Tier = PlanTier.Elite,
            Category = PlanCategory.Translation,
            MaxModules = 0,
            MonthlyCharacterLimit = 900_000,
            MonthlyPriceUsd = 19.99m,
            SupportsAutoRouting = true,
            SupportsFallback = true,
            IsActive = true
        };
        db.Plans.Add(plan);
        db.SaveChanges();
        db.PlanModelAllowances.AddRange(
            new PlanModelAllowance { PlanId = plan.Id, Provider = TranslationProvider.AzureTranslator, IsAllowed = true, Priority = 1 },
            new PlanModelAllowance { PlanId = plan.Id, Provider = TranslationProvider.GoogleCloudTranslate, IsAllowed = true, Priority = 2 },
            new PlanModelAllowance { PlanId = plan.Id, Provider = TranslationProvider.DeepL, IsAllowed = true, Priority = 3 });
        db.SaveChanges();
        return db.Plans.Include(p => p.ModelAllowances).First(p => p.Id == plan.Id);
    }

    public static GuildSettings SeedGuildSettings(OrbitaDbContext db, int tenantId, ulong guildId = 1)
    {
        var settings = new GuildSettings
        {
            TenantId = tenantId,
            DiscordGuildId = guildId,
            DefaultLanguageCode = "en",
            PreferredProvider = TranslationProvider.AzureTranslator,
            TranslationEnabled = true,
            UseThreadReplies = false,
            UseEmbedMode = false,
            ReactionRolesEnabled = false,
            UpdatedAt = DateTime.UtcNow
        };
        db.GuildSettings.Add(settings);
        db.SaveChanges();
        return settings;
    }

    public static GuildSettings SeedGuildSettingsWithCommunity(OrbitaDbContext db, int tenantId, ulong guildId = 1)
    {
        var settings = new GuildSettings
        {
            TenantId = tenantId,
            DiscordGuildId = guildId,
            DefaultLanguageCode = "en",
            PreferredProvider = TranslationProvider.AzureTranslator,
            TranslationEnabled = true,
            WelcomeChannelId = 100,
            WelcomeMessage = "Welcome {username} to {server}! We now have {membercount} members!",
            LeaveMessage = "{username} has left {server}.",
            WelcomeEmbedEnabled = true,
            StarboardChannelId = 200,
            StarboardThreshold = 3,
            StarboardEmoji = "\u2b50",
            AutoModEnabled = true,
            LevelingEnabled = true,
            LevelUpChannelId = 300,
            XpPerMessage = 20,
            XpCooldownSeconds = 60,
            CustomCommandsEnabled = true,
            CommandPrefix = "!",
            UpdatedAt = DateTime.UtcNow
        };
        db.GuildSettings.Add(settings);
        db.SaveChanges();
        return settings;
    }

    public static AutoModRule SeedAutoModRule(OrbitaDbContext db, int guildSettingsId, string pattern = "badword", bool isRegex = false, AutoModAction action = AutoModAction.Delete)
    {
        var rule = new AutoModRule
        {
            GuildSettingsId = guildSettingsId,
            Pattern = pattern,
            IsRegex = isRegex,
            Action = action,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
        db.AutoModRules.Add(rule);
        db.SaveChanges();
        return rule;
    }

    public static CustomCommand SeedCustomCommand(OrbitaDbContext db, int guildSettingsId, string trigger = "hello", string response = "Hello there!", bool isEmbed = false)
    {
        var cmd = new CustomCommand
        {
            GuildSettingsId = guildSettingsId,
            Trigger = trigger,
            Response = response,
            IsEmbed = isEmbed,
            UsageCount = 0,
            CreatedAt = DateTime.UtcNow
        };
        db.CustomCommands.Add(cmd);
        db.SaveChanges();
        return cmd;
    }

    public static UserLevel SeedUserLevel(OrbitaDbContext db, int tenantId, ulong discordUserId = 12345, long xp = 0, int level = 0)
    {
        var userLevel = new UserLevel
        {
            TenantId = tenantId,
            DiscordUserId = discordUserId,
            Username = "TestUser",
            XP = xp,
            Level = level,
            LastXpGrant = DateTime.UtcNow.AddMinutes(-5),
            CreatedAt = DateTime.UtcNow
        };
        db.UserLevels.Add(userLevel);
        db.SaveChanges();
        return userLevel;
    }

    public static LevelReward SeedLevelReward(OrbitaDbContext db, int guildSettingsId, int level = 5, ulong roleId = 999)
    {
        var reward = new LevelReward
        {
            GuildSettingsId = guildSettingsId,
            Level = level,
            RoleId = roleId,
            RoleName = "Level " + level + " Role",
            CreatedAt = DateTime.UtcNow
        };
        db.LevelRewards.Add(reward);
        db.SaveChanges();
        return reward;
    }

    // --- Bot Feature Plan Seeders ---

    public static Plan SeedBotStarterPlan(OrbitaDbContext db)
    {
        var plan = new Plan
        {
            Name = "Bot Starter",
            Tier = PlanTier.Basic,
            Category = PlanCategory.BotFeatures,
            MaxModules = 1,
            MonthlyCharacterLimit = 0,
            MonthlyPriceUsd = 4.99m,
            IsActive = true
        };
        db.Plans.Add(plan);
        db.SaveChanges();
        return plan;
    }

    public static Plan SeedBotPlusPlan(OrbitaDbContext db)
    {
        var plan = new Plan
        {
            Name = "Bot Plus",
            Tier = PlanTier.Pro,
            Category = PlanCategory.BotFeatures,
            MaxModules = 2,
            MonthlyCharacterLimit = 0,
            MonthlyPriceUsd = 9.99m,
            IsActive = true
        };
        db.Plans.Add(plan);
        db.SaveChanges();
        return plan;
    }

    public static Plan SeedBotProPlan(OrbitaDbContext db)
    {
        var plan = new Plan
        {
            Name = "Bot Pro",
            Tier = PlanTier.Elite,
            Category = PlanCategory.BotFeatures,
            MaxModules = 4,
            MonthlyCharacterLimit = 0,
            MonthlyPriceUsd = 14.99m,
            IsActive = true
        };
        db.Plans.Add(plan);
        db.SaveChanges();
        return plan;
    }

    // --- Translation Plan Seeders (new tiers) ---

    public static Plan SeedTranslateStarterPlan(OrbitaDbContext db)
    {
        var plan = new Plan
        {
            Name = "Translate Starter",
            Tier = PlanTier.Basic,
            Category = PlanCategory.Translation,
            MaxModules = 0,
            MonthlyCharacterLimit = 150_000,
            MonthlyPriceUsd = 4.99m,
            IsActive = true
        };
        db.Plans.Add(plan);
        db.SaveChanges();
        db.PlanModelAllowances.Add(new PlanModelAllowance
        {
            PlanId = plan.Id,
            Provider = TranslationProvider.AzureTranslator,
            IsAllowed = true,
            Priority = 1,
            MonthlyCharacterCap = 150_000
        });
        db.SaveChanges();
        return db.Plans.Include(p => p.ModelAllowances).First(p => p.Id == plan.Id);
    }

    public static Plan SeedTranslatePlusPlan(OrbitaDbContext db)
    {
        var plan = new Plan
        {
            Name = "Translate Plus",
            Tier = PlanTier.Pro,
            Category = PlanCategory.Translation,
            MaxModules = 0,
            MonthlyCharacterLimit = 400_000,
            MonthlyPriceUsd = 9.99m,
            SupportsAutoRouting = true,
            SupportsFallback = true,
            IsActive = true
        };
        db.Plans.Add(plan);
        db.SaveChanges();
        db.PlanModelAllowances.AddRange(
            new PlanModelAllowance { PlanId = plan.Id, Provider = TranslationProvider.AzureTranslator, IsAllowed = true, Priority = 1, MonthlyCharacterCap = 400_000 },
            new PlanModelAllowance { PlanId = plan.Id, Provider = TranslationProvider.GoogleCloudTranslate, IsAllowed = true, Priority = 2, MonthlyCharacterCap = 125_000 });
        db.SaveChanges();
        return db.Plans.Include(p => p.ModelAllowances).First(p => p.Id == plan.Id);
    }

    public static Plan SeedTranslateProPlan(OrbitaDbContext db)
    {
        var plan = new Plan
        {
            Name = "Translate Pro",
            Tier = PlanTier.Elite,
            Category = PlanCategory.Translation,
            MaxModules = 0,
            MonthlyCharacterLimit = 900_000,
            MonthlyPriceUsd = 14.99m,
            SupportsAutoRouting = true,
            SupportsFallback = true,
            IsActive = true
        };
        db.Plans.Add(plan);
        db.SaveChanges();
        db.PlanModelAllowances.AddRange(
            new PlanModelAllowance { PlanId = plan.Id, Provider = TranslationProvider.AzureTranslator, IsAllowed = true, Priority = 1, MonthlyCharacterCap = 900_000 },
            new PlanModelAllowance { PlanId = plan.Id, Provider = TranslationProvider.GoogleCloudTranslate, IsAllowed = true, Priority = 2, MonthlyCharacterCap = 200_000 },
            new PlanModelAllowance { PlanId = plan.Id, Provider = TranslationProvider.DeepL, IsAllowed = true, Priority = 3, MonthlyCharacterCap = 75_000 });
        db.SaveChanges();
        return db.Plans.Include(p => p.ModelAllowances).First(p => p.Id == plan.Id);
    }

    // --- Module Selection Helper ---

    public static TenantModuleSelection SeedModuleSelection(OrbitaDbContext db, int tenantId, FeatureModule module)
    {
        var selection = new TenantModuleSelection
        {
            TenantId = tenantId,
            Module = module,
            ActivatedAt = DateTime.UtcNow
        };
        db.TenantModuleSelections.Add(selection);
        db.SaveChanges();
        return selection;
    }

    public static (Tenant Tenant, TenantSubscription Subscription, TenantPlanState PlanState, TenantCreditBalance Credits)
        SeedTenantWithBotPlan(OrbitaDbContext db, Plan botPlan, ulong guildId = 1, params FeatureModule[] modules)
    {
        var (tenant, subscription, planState, credits) = SeedTenantWithPlan(db, botPlan, guildId);

        foreach (var module in modules)
            SeedModuleSelection(db, tenant.Id, module);

        return (tenant, subscription, planState, credits);
    }
}
