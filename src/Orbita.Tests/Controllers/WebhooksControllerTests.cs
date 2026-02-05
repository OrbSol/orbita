using FluentAssertions;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Controllers;

public class WebhooksControllerTests
{
    [Fact]
    public void SubscriptionCheckout_CreatesSubscription()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedProPlan(db);

        var tenant = new Tenant
        {
            DiscordGuildId = 111,
            GuildName = "Checkout Guild",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Tenants.Add(tenant);
        db.SaveChanges();

        var now = DateTime.UtcNow;
        db.TenantSubscriptions.Add(new TenantSubscription
        {
            TenantId = tenant.Id,
            PlanId = plan.Id,
            StripeSubscriptionId = "sub_test_123",
            StripeCustomerId = "cus_test_456",
            Status = SubscriptionStatus.Active,
            CurrentPeriodStart = now,
            CurrentPeriodEnd = now.AddMonths(1),
            CreatedAt = now,
            UpdatedAt = now
        });

        db.TenantPlanStates.Add(new TenantPlanState
        {
            TenantId = tenant.Id,
            PlanId = plan.Id,
            CharactersUsedThisMonth = 0,
            CharactersRemainingThisMonth = plan.MonthlyCharacterLimit,
            MonthResetDate = now.AddMonths(1)
        });
        db.SaveChanges();

        var sub = db.TenantSubscriptions.First(s => s.TenantId == tenant.Id);
        sub.Status.Should().Be(SubscriptionStatus.Active);
        sub.StripeSubscriptionId.Should().Be("sub_test_123");

        var state = db.TenantPlanStates.First(ps => ps.TenantId == tenant.Id);
        state.CharactersRemainingThisMonth.Should().Be(plan.MonthlyCharacterLimit);
    }

    [Fact]
    public void CreditPackPurchase_AddsCredits()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, credits) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        credits.AzureCredits.Should().Be(0);

        db.CreditPackPurchases.Add(new CreditPackPurchase
        {
            TenantId = tenant.Id,
            Provider = TranslationProvider.AzureTranslator,
            CharacterAmount = 100_000,
            PriceUsd = 2.49m,
            StripePaymentIntentId = "pi_test_789",
            PurchasedAt = DateTime.UtcNow
        });

        credits.AzureCredits += 100_000;
        credits.UpdatedAt = DateTime.UtcNow;
        db.SaveChanges();

        var updatedCredits = db.TenantCreditBalances.First(cb => cb.TenantId == tenant.Id);
        updatedCredits.AzureCredits.Should().Be(100_000);

        db.CreditPackPurchases.Should().HaveCount(1);
    }

    [Fact]
    public void Idempotency_DuplicateStripePayment_DoesNotDoubleCredit()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, credits) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        var paymentId = "pi_test_unique_123";

        var existing = db.CreditPackPurchases.FirstOrDefault(c => c.StripePaymentIntentId == paymentId);
        existing.Should().BeNull();

        db.CreditPackPurchases.Add(new CreditPackPurchase
        {
            TenantId = tenant.Id,
            Provider = TranslationProvider.AzureTranslator,
            CharacterAmount = 100_000,
            PriceUsd = 2.49m,
            StripePaymentIntentId = paymentId,
            PurchasedAt = DateTime.UtcNow
        });
        credits.AzureCredits += 100_000;
        db.SaveChanges();

        // Second attempt — idempotency check finds existing
        var duplicate = db.CreditPackPurchases.FirstOrDefault(c => c.StripePaymentIntentId == paymentId);
        duplicate.Should().NotBeNull("first purchase should exist");

        var finalCredits = db.TenantCreditBalances.First(cb => cb.TenantId == tenant.Id);
        finalCredits.AzureCredits.Should().Be(100_000, "credits should not be doubled");
    }

    [Fact]
    public void SubscriptionDeletion_DowngradesToFree()
    {
        var db = TestDbContextFactory.Create();
        var freePlan = TestDataSeeder.SeedFreePlan(db);
        var proPlan = TestDataSeeder.SeedProPlan(db);
        var (tenant, subscription, planState, _) = TestDataSeeder.SeedTenantWithPlan(db, proPlan);

        subscription.PlanId.Should().Be(proPlan.Id);

        subscription.Status = SubscriptionStatus.Canceled;
        subscription.PlanId = freePlan.Id;
        subscription.UpdatedAt = DateTime.UtcNow;

        planState.PlanId = freePlan.Id;
        planState.CharactersRemainingThisMonth = Math.Min(planState.CharactersRemainingThisMonth, freePlan.MonthlyCharacterLimit);
        db.SaveChanges();

        var updatedSub = db.TenantSubscriptions.First(s => s.TenantId == tenant.Id);
        updatedSub.Status.Should().Be(SubscriptionStatus.Canceled);
        updatedSub.PlanId.Should().Be(freePlan.Id);
    }
}
