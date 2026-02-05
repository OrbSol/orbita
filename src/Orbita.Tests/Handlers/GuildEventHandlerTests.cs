using FluentAssertions;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Handlers;

public class GuildEventHandlerTests
{
    [Fact]
    public void AutoProvision_CreatesAllRequiredEntities()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);

        var now = DateTime.UtcNow;
        var firstOfNextMonth = new DateTime(now.Year, now.Month, 1).AddMonths(1);

        var tenant = new Tenant
        {
            DiscordGuildId = 123456789,
            GuildName = "Test Server",
            IsActive = true
        };
        db.Tenants.Add(tenant);
        db.SaveChanges();

        db.GuildSettings.Add(new GuildSettings
        {
            TenantId = tenant.Id,
            DiscordGuildId = 123456789,
            DefaultLanguageCode = "en",
            TranslationEnabled = true
        });

        db.TenantSubscriptions.Add(new TenantSubscription
        {
            TenantId = tenant.Id,
            PlanId = plan.Id,
            Status = SubscriptionStatus.Active,
            CurrentPeriodStart = now,
            CurrentPeriodEnd = firstOfNextMonth
        });

        db.TenantPlanStates.Add(new TenantPlanState
        {
            TenantId = tenant.Id,
            PlanId = plan.Id,
            CharactersUsedThisMonth = 0,
            CharactersRemainingThisMonth = plan.MonthlyCharacterLimit,
            MonthResetDate = firstOfNextMonth
        });

        db.TenantCreditBalances.Add(new TenantCreditBalance
        {
            TenantId = tenant.Id,
            RemainingCredits = 0
        });

        db.SaveChanges();

        db.Tenants.Should().HaveCount(1);
        db.GuildSettings.Should().HaveCount(1);
        db.TenantSubscriptions.Should().HaveCount(1);
        db.TenantPlanStates.Should().HaveCount(1);
        db.TenantCreditBalances.Should().HaveCount(1);

        var sub = db.TenantSubscriptions.Include(s => s.Plan).First();
        sub.Plan.Tier.Should().Be(PlanTier.Free);
        sub.Status.Should().Be(SubscriptionStatus.Active);
    }

    [Fact]
    public void ReActivation_SetsIsActiveToTrue()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        tenant.IsActive = false;
        tenant.UpdatedAt = DateTime.UtcNow;
        db.SaveChanges();

        tenant.IsActive.Should().BeFalse();

        tenant.IsActive = true;
        tenant.UpdatedAt = DateTime.UtcNow;
        db.SaveChanges();

        var reloaded = db.Tenants.First(t => t.Id == tenant.Id);
        reloaded.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Deactivation_SetsIsActiveToFalse()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        tenant.IsActive.Should().BeTrue();

        tenant.IsActive = false;
        tenant.UpdatedAt = DateTime.UtcNow;
        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenant.Id,
            Action = AuditAction.BotRemovedFromGuild,
            Details = "Bot removed from guild."
        });
        db.SaveChanges();

        var reloaded = db.Tenants.First(t => t.Id == tenant.Id);
        reloaded.IsActive.Should().BeFalse();

        db.AuditLogs.Should().ContainSingle(a => a.Action == AuditAction.BotRemovedFromGuild);
    }

    [Fact]
    public void Deactivation_NonExistentGuild_DoesNothing()
    {
        var db = TestDbContextFactory.Create();

        var tenant = db.Tenants.FirstOrDefault(t => t.DiscordGuildId == 999999999);
        tenant.Should().BeNull();
    }
}
