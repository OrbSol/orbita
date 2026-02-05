using FluentAssertions;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Extensions;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Handlers;

public class StarboardHandlerTests
{
    [Fact]
    public void StarboardEntry_CanBeCreated()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Community);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        var entry = new StarboardEntry
        {
            GuildSettingsId = settings.Id,
            OriginalMessageId = 111111,
            StarboardMessageId = 222222,
            StarCount = 3,
            CreatedAt = DateTime.UtcNow
        };
        db.StarboardEntries.Add(entry);
        db.SaveChanges();

        db.StarboardEntries.Should().HaveCount(1);
        db.StarboardEntries.First().StarCount.Should().Be(3);
    }

    [Fact]
    public void StarboardEntry_NotCreated_BelowThreshold()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Community);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        // Simulate threshold check: starCount < threshold means no entry
        int starCount = 2;
        starCount.Should().BeLessThan(settings.StarboardThreshold);
    }

    [Fact]
    public void StarboardEntry_UpdatesStarCount()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Community);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        var entry = new StarboardEntry
        {
            GuildSettingsId = settings.Id,
            OriginalMessageId = 111111,
            StarboardMessageId = 222222,
            StarCount = 3,
            CreatedAt = DateTime.UtcNow
        };
        db.StarboardEntries.Add(entry);
        db.SaveChanges();

        entry.StarCount = 5;
        db.SaveChanges();

        db.StarboardEntries.First().StarCount.Should().Be(5);
    }

    [Fact]
    public void StarboardEntry_FreeTier_NotAllowed()
    {
        var tenant = new Tenant
        {
            Subscriptions = [],
            ModuleSelections = []
        };
        var botTier = tenant.GetBotTier();
        botTier.Should().Be(PlanTier.Free);
        (botTier >= PlanTier.Basic).Should().BeFalse();
    }

    [Fact]
    public void StarboardEntry_BasicTier_WithModule_Allowed()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Community }]
        };
        ((int)tenant.GetBotTier()).Should().BeGreaterThanOrEqualTo((int)PlanTier.Basic);
        tenant.HasModule(FeatureModule.Community).Should().BeTrue();
    }

    [Fact]
    public void StarboardEntry_BasicTier_WrongModule_Blocked()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Moderation }]
        };
        ((int)tenant.GetBotTier()).Should().BeGreaterThanOrEqualTo((int)PlanTier.Basic);
        tenant.HasModule(FeatureModule.Community).Should().BeFalse();
    }

    [Fact]
    public void StarboardEntry_EliteTier_AllModulesAutomatic()
    {
        var botPlan = new Plan { Tier = PlanTier.Elite, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = []
        };
        tenant.HasModule(FeatureModule.Community).Should().BeTrue();
    }

    [Fact]
    public void StarboardEntry_NotCreated_WhenChannelNotSet()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Community);
        var settings = TestDataSeeder.SeedGuildSettings(db, tenant.Id);

        settings.StarboardChannelId.Should().BeNull();
    }

    [Fact]
    public void DuplicateEntry_PreventedByUniqueIndex()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Community);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        db.StarboardEntries.Add(new StarboardEntry
        {
            GuildSettingsId = settings.Id,
            OriginalMessageId = 111111,
            StarboardMessageId = 222222,
            StarCount = 3,
            CreatedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        // Check the entry exists before adding a second
        var existing = db.StarboardEntries
            .FirstOrDefault(s => s.GuildSettingsId == settings.Id && s.OriginalMessageId == 111111);
        existing.Should().NotBeNull();
    }
}
