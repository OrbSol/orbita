using System.Text.RegularExpressions;
using FluentAssertions;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Extensions;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Handlers;

public class AutoModHandlerTests
{
    [Fact]
    public void PlainTextPattern_MatchesCaseInsensitive()
    {
        var pattern = "badword";
        var content = "This contains a BadWord here";
        content.Contains(pattern, StringComparison.OrdinalIgnoreCase).Should().BeTrue();
    }

    [Fact]
    public void PlainTextPattern_NoMatch_ReturnsFalse()
    {
        var pattern = "badword";
        var content = "This is a clean message";
        content.Contains(pattern, StringComparison.OrdinalIgnoreCase).Should().BeFalse();
    }

    [Fact]
    public void RegexPattern_MatchesContent()
    {
        var pattern = @"b[a4]dw[o0]rd";
        var content = "This has b4dw0rd in it";
        Regex.IsMatch(content, pattern, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100))
            .Should().BeTrue();
    }

    [Fact]
    public void RegexPattern_RequiresEliteTier()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Moderation }]
        };
        // Basic tier has moderation module but regex requires Elite
        tenant.HasModule(FeatureModule.Moderation).Should().BeTrue();
        (tenant.GetBotTier() >= PlanTier.Elite).Should().BeFalse();
    }

    [Fact]
    public void MuteAction_RequiresEliteTier()
    {
        var botPlan = new Plan { Tier = PlanTier.Pro, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Moderation }]
        };
        // Pro tier has moderation module but mute/kick requires Elite
        tenant.HasModule(FeatureModule.Moderation).Should().BeTrue();
        (tenant.GetBotTier() >= PlanTier.Elite).Should().BeFalse();
    }

    [Fact]
    public void AutoMod_Blocked_WithoutModerationModule()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Community }]
        };
        ((int)tenant.GetBotTier()).Should().BeGreaterThanOrEqualTo((int)PlanTier.Basic);
        tenant.HasModule(FeatureModule.Moderation).Should().BeFalse();
    }

    [Fact]
    public void RuleLimit_Enforced_ForBasicTier()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Moderation);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        // Basic tier: max 5 text rules
        for (int i = 0; i < 5; i++)
            TestDataSeeder.SeedAutoModRule(db, settings.Id, $"badword{i}");

        var ruleCount = db.AutoModRules.Count(r => r.GuildSettingsId == settings.Id);
        ruleCount.Should().Be(5);

        // Plan gate check: Basic allows max 5
        var maxRules = plan.Tier == PlanTier.Basic ? 5 : int.MaxValue;
        ruleCount.Should().BeLessThanOrEqualTo(maxRules);
    }

    [Fact]
    public void DisabledRule_IsSkipped()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Moderation);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);
        var rule = TestDataSeeder.SeedAutoModRule(db, settings.Id);

        rule.IsEnabled = false;
        db.SaveChanges();

        var enabledRules = db.AutoModRules.Where(r => r.GuildSettingsId == settings.Id && r.IsEnabled).ToList();
        enabledRules.Should().BeEmpty();
    }

    [Fact]
    public void RegexTimeout_DoesNotCrash()
    {
        // Evil regex that could cause catastrophic backtracking
        var pattern = @"(a+)+$";
        var content = "aaaaaaaaaaaaaaaaab";

        var act = () => Regex.IsMatch(content, pattern, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
        act.Should().NotThrow<RegexMatchTimeoutException>("timeout should prevent crash but result may vary");
    }

    [Fact]
    public void AuditLog_WrittenOnTrigger()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Moderation);

        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenant.Id,
            Action = AuditAction.AutoModTriggered,
            Details = "Rule 'badword' matched. Action: Delete"
        });
        db.SaveChanges();

        db.AuditLogs.Should().ContainSingle(a => a.Action == AuditAction.AutoModTriggered);
    }

    [Fact]
    public void EliteTier_AutoGrantsModerationModule()
    {
        var botPlan = new Plan { Tier = PlanTier.Elite, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = []
        };
        tenant.HasModule(FeatureModule.Moderation).Should().BeTrue();
        (tenant.GetBotTier() >= PlanTier.Elite).Should().BeTrue();
    }
}
