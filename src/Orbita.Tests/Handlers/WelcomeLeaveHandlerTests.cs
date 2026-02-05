using FluentAssertions;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Extensions;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Handlers;

public class WelcomeLeaveHandlerTests
{
    // Mirrors WelcomeLeaveHandler.ReplaceTemplateVars logic for testing without BotWorker reference
    private static string? ReplaceTemplateVars(string? template, string username, string serverName, int memberCount)
    {
        return template?
            .Replace("{username}", username)
            .Replace("{server}", serverName)
            .Replace("{membercount}", memberCount.ToString());
    }

    [Fact]
    public void TemplateReplacement_SubstitutesAllVariables()
    {
        var result = ReplaceTemplateVars(
            "Welcome {username} to {server}! Members: {membercount}", "Alice", "Test Server", 42);
        result.Should().Be("Welcome Alice to Test Server! Members: 42");
    }

    [Fact]
    public void TemplateReplacement_HandlesNullMessage_Gracefully()
    {
        var result = ReplaceTemplateVars(null!, "Alice", "Server", 10);
        result.Should().BeNull();
    }

    [Fact]
    public void TemplateReplacement_NoVariables_ReturnsUnchanged()
    {
        var result = ReplaceTemplateVars("Hello world", "Alice", "Server", 10);
        result.Should().Be("Hello world");
    }

    [Fact]
    public void WelcomeSettings_ChannelIdNotSet_MeansNoWelcome()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);
        var settings = TestDataSeeder.SeedGuildSettings(db, tenant.Id);

        settings.WelcomeChannelId.Should().BeNull();
        settings.WelcomeMessage.Should().BeNull();
    }

    [Fact]
    public void WelcomeSettings_WithCommunity_HasChannelAndMessages()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        settings.WelcomeChannelId.Should().Be(100);
        settings.WelcomeMessage.Should().Contain("{username}");
        settings.LeaveMessage.Should().Contain("{username}");
        settings.WelcomeEmbedEnabled.Should().BeTrue();
    }

    [Fact]
    public void EmbedWelcome_RequiresCommunityModule()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenantWithModule = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Community }]
        };
        tenantWithModule.HasModule(FeatureModule.Community).Should().BeTrue();

        var tenantWithoutModule = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Engagement }]
        };
        tenantWithoutModule.HasModule(FeatureModule.Community).Should().BeFalse();
    }

    [Fact]
    public void PlainTextWelcome_AvailableToFreeTier()
    {
        // Plain text welcome/leave is free for all tiers — no bot plan or module needed
        var tenant = new Tenant
        {
            Subscriptions = [],
            ModuleSelections = []
        };
        var botTier = tenant.GetBotTier();
        // Plain text welcome is available regardless of tier
        botTier.Should().Be(PlanTier.Free);
    }

    [Fact]
    public void AuditLog_CanBeWritten_ForWelcomeMessage()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenant.Id,
            Action = AuditAction.WelcomeMessageSent,
            Details = "Welcome message sent for user Alice"
        });
        db.SaveChanges();

        db.AuditLogs.Should().ContainSingle(a => a.Action == AuditAction.WelcomeMessageSent);
    }

    [Fact]
    public void AuditLog_CanBeWritten_ForLeaveMessage()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenant.Id,
            Action = AuditAction.LeaveMessageSent,
            Details = "Leave message sent for user Bob"
        });
        db.SaveChanges();

        db.AuditLogs.Should().ContainSingle(a => a.Action == AuditAction.LeaveMessageSent);
    }
}
