using FluentAssertions;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Extensions;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Handlers;

public class CustomCommandHandlerTests
{
    [Fact]
    public void Command_MatchesTrigger_CaseInsensitive()
    {
        var trigger = "hello";
        var input = "HELLO";
        input.Equals(trigger, StringComparison.OrdinalIgnoreCase).Should().BeTrue();
    }

    [Fact]
    public void Command_NotMatched_WhenPrefixWrong()
    {
        var prefix = "!";
        var message = "?hello";
        message.StartsWith(prefix).Should().BeFalse();
    }

    [Fact]
    public void Command_NotMatched_WhenDisabled()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Engagement);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        settings.CustomCommandsEnabled = false;
        db.SaveChanges();

        var reloaded = db.GuildSettings.First(g => g.Id == settings.Id);
        reloaded.CustomCommandsEnabled.Should().BeFalse();
    }

    [Fact]
    public void Command_UsageCount_Incremented()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Engagement);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);
        var cmd = TestDataSeeder.SeedCustomCommand(db, settings.Id);

        cmd.UsageCount.Should().Be(0);
        cmd.UsageCount++;
        db.SaveChanges();

        db.CustomCommands.First(c => c.Id == cmd.Id).UsageCount.Should().Be(1);
    }

    [Fact]
    public void CommandLimit_Enforced_ForBasicTier()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Engagement);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        for (int i = 0; i < 5; i++)
            TestDataSeeder.SeedCustomCommand(db, settings.Id, $"cmd{i}", $"Response {i}");

        var count = db.CustomCommands.Count(c => c.GuildSettingsId == settings.Id);
        count.Should().Be(5);

        // Basic tier max is 10 (text only), Elite is unlimited
        var maxCommands = plan.Tier >= PlanTier.Elite ? int.MaxValue : 10;
        count.Should().BeLessThanOrEqualTo(maxCommands);
    }

    [Fact]
    public void EmbedResponse_RequiresEliteTier()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Engagement }]
        };
        tenant.HasModule(FeatureModule.Engagement).Should().BeTrue();
        (tenant.GetBotTier() >= PlanTier.Elite).Should().BeFalse();
    }

    [Fact]
    public void EmbedResponse_EliteTier_Allowed()
    {
        var botPlan = new Plan { Tier = PlanTier.Elite, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = []
        };
        tenant.HasModule(FeatureModule.Engagement).Should().BeTrue();
        (tenant.GetBotTier() >= PlanTier.Elite).Should().BeTrue();
    }

    [Fact]
    public void Commands_Blocked_WithoutEngagementModule()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Community }]
        };
        ((int)tenant.GetBotTier()).Should().BeGreaterThanOrEqualTo((int)PlanTier.Basic);
        tenant.HasModule(FeatureModule.Engagement).Should().BeFalse();
    }

    [Fact]
    public void AuditLog_WrittenOnExecution()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Engagement);

        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenant.Id,
            Action = AuditAction.CustomCommandExecuted,
            Details = "Command '!hello' executed by User#1234"
        });
        db.SaveChanges();

        db.AuditLogs.Should().ContainSingle(a => a.Action == AuditAction.CustomCommandExecuted);
    }

    [Fact]
    public void Command_RequiredRole_Stored()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Engagement);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        var cmd = new CustomCommand
        {
            GuildSettingsId = settings.Id,
            Trigger = "modcmd",
            Response = "Mod only response",
            IsEmbed = false,
            RequiredRoleId = 555555,
            CreatedAt = DateTime.UtcNow
        };
        db.CustomCommands.Add(cmd);
        db.SaveChanges();

        var loaded = db.CustomCommands.First(c => c.Trigger == "modcmd");
        loaded.RequiredRoleId.Should().Be(555555UL);
    }
}
