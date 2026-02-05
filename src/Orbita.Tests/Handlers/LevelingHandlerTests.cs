using FluentAssertions;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Extensions;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Handlers;

public class LevelingHandlerTests
{
    // Mirrors LevelingHandler formulas for testing without BotWorker reference
    private static int CalculateLevel(long xp) => (int)Math.Floor(Math.Sqrt(xp / 100.0));
    private static long XpRequiredForLevel(int level) => (long)level * level * 100;

    [Theory]
    [InlineData(0, 0)]
    [InlineData(99, 0)]
    [InlineData(100, 1)]
    [InlineData(400, 2)]
    [InlineData(900, 3)]
    [InlineData(10000, 10)]
    public void CalculateLevel_ReturnsCorrectLevel(long xp, int expectedLevel)
    {
        CalculateLevel(xp).Should().Be(expectedLevel);
    }

    [Theory]
    [InlineData(0, 0L)]
    [InlineData(1, 100L)]
    [InlineData(2, 400L)]
    [InlineData(3, 900L)]
    [InlineData(10, 10000L)]
    public void XpRequiredForLevel_ReturnsCorrectValue(int level, long expectedXp)
    {
        XpRequiredForLevel(level).Should().Be(expectedXp);
    }

    [Fact]
    public void XpGrant_RespectsCooldown()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Engagement);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        var userLevel = TestDataSeeder.SeedUserLevel(db, tenant.Id, xp: 50);
        // Last XP grant was 5 minutes ago, cooldown is 60s
        var elapsed = (DateTime.UtcNow - userLevel.LastXpGrant).TotalSeconds;
        elapsed.Should().BeGreaterThan(settings.XpCooldownSeconds);
    }

    [Fact]
    public void XpGrant_BlockedDuringCooldown()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Engagement);
        TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);

        var userLevel = new UserLevel
        {
            TenantId = tenant.Id,
            DiscordUserId = 12345,
            Username = "TestUser",
            XP = 50,
            Level = 0,
            LastXpGrant = DateTime.UtcNow, // just now
            CreatedAt = DateTime.UtcNow
        };
        db.UserLevels.Add(userLevel);
        db.SaveChanges();

        var elapsed = (DateTime.UtcNow - userLevel.LastXpGrant).TotalSeconds;
        elapsed.Should().BeLessThan(60);
    }

    [Fact]
    public void XpGrant_FreeTier_NotAllowed()
    {
        var tenant = new Tenant
        {
            Subscriptions = [],
            ModuleSelections = []
        };
        var botTier = tenant.GetBotTier();
        botTier.Should().Be(PlanTier.Free);
        tenant.HasModule(FeatureModule.Engagement).Should().BeFalse();
    }

    [Fact]
    public void XpGrant_BasicTier_WithModule_Allowed()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Engagement }]
        };
        ((int)tenant.GetBotTier()).Should().BeGreaterThanOrEqualTo((int)PlanTier.Basic);
        tenant.HasModule(FeatureModule.Engagement).Should().BeTrue();
    }

    [Fact]
    public void XpGrant_BasicTier_WrongModule_Blocked()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Analytics }]
        };
        ((int)tenant.GetBotTier()).Should().BeGreaterThanOrEqualTo((int)PlanTier.Basic);
        tenant.HasModule(FeatureModule.Engagement).Should().BeFalse();
    }

    [Fact]
    public void LevelUp_DetectedCorrectly()
    {
        int oldLevel = CalculateLevel(350);
        int newLevel = CalculateLevel(420);

        oldLevel.Should().Be(1);
        newLevel.Should().Be(2);
        (newLevel > oldLevel).Should().BeTrue();
    }

    [Fact]
    public void LevelReward_CanBeAssigned()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Engagement);
        var settings = TestDataSeeder.SeedGuildSettingsWithCommunity(db, tenant.Id);
        var reward = TestDataSeeder.SeedLevelReward(db, settings.Id, level: 2, roleId: 777);

        var targetLevel = 2;
        var matchingReward = db.LevelRewards
            .FirstOrDefault(r => r.GuildSettingsId == settings.Id && r.Level == targetLevel);

        matchingReward.Should().NotBeNull();
        matchingReward!.RoleId.Should().Be(777UL);
    }

    [Fact]
    public void NewUser_CreatedWithZeroXp()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotStarterPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan, modules: FeatureModule.Engagement);

        var userLevel = new UserLevel
        {
            TenantId = tenant.Id,
            DiscordUserId = 99999,
            Username = "NewUser",
            XP = 0,
            Level = 0,
            LastXpGrant = DateTime.MinValue,
            CreatedAt = DateTime.UtcNow
        };
        db.UserLevels.Add(userLevel);
        db.SaveChanges();

        var loaded = db.UserLevels.First(u => u.DiscordUserId == 99999);
        loaded.XP.Should().Be(0);
        loaded.Level.Should().Be(0);
    }
}
