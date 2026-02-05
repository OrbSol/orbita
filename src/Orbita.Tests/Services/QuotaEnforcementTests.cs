using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Orbita.Core.Enums;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Services;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Services;

public class QuotaEnforcementTests
{
    private readonly Mock<ILogger<TranslationRouter>> _logger = new();

    private static ITranslationProvider CreateAzureProvider(string result = "translated")
    {
        var mock = new Mock<ITranslationProvider>();
        mock.Setup(p => p.ProviderType).Returns(TranslationProvider.AzureTranslator);
        mock.Setup(p => p.TranslateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TranslationResult(result, "en", result.Length, TranslationProvider.AzureTranslator, 50, true));
        return mock.Object;
    }

    [Fact]
    public async Task CharacterCounting_TracksTotalCharsCorrectly()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        var providers = new[] { CreateAzureProvider("hola") };
        var router = new TranslationRouter(db, providers, _logger.Object);

        await router.TranslateAsync(tenant.Id, "hello", "es"); // 5 chars
        await router.TranslateAsync(tenant.Id, "world", "es"); // 5 chars
        await router.TranslateAsync(tenant.Id, "test", "es");  // 4 chars

        var state = db.TenantPlanStates.First(ps => ps.TenantId == tenant.Id);
        state.CharactersUsedThisMonth.Should().Be(14);
        state.CharactersRemainingThisMonth.Should().Be(50_000 - 14);
    }

    [Fact]
    public async Task MonthlyUsage_IncrementsTranslationCount()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        var providers = new[] { CreateAzureProvider("hola") };
        var router = new TranslationRouter(db, providers, _logger.Object);

        await router.TranslateAsync(tenant.Id, "hello", "es");
        await router.TranslateAsync(tenant.Id, "world", "es");

        var now = DateTime.UtcNow;
        var usage = db.TenantMonthlyUsages.First(u => u.TenantId == tenant.Id && u.Year == now.Year && u.Month == now.Month);
        usage.TranslationCount.Should().Be(2);
        usage.CharactersTranslated.Should().Be(10);
        usage.CharactersFromPlan.Should().Be(10);
        usage.CharactersFromCredits.Should().Be(0);
    }

    [Fact]
    public async Task CreditDeduction_DeductsFromCorrectProviderPool()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, planState, credits) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        planState.CharactersRemainingThisMonth = 0;
        planState.CharactersUsedThisMonth = 50_000;
        credits.AzureCredits = 1000;
        credits.GoogleCredits = 500;
        db.SaveChanges();

        var providers = new[] { CreateAzureProvider("hola") };
        var router = new TranslationRouter(db, providers, _logger.Object);

        await router.TranslateAsync(tenant.Id, "hello", "es"); // 5 chars

        var updatedCredits = db.TenantCreditBalances.First(cb => cb.TenantId == tenant.Id);
        updatedCredits.AzureCredits.Should().Be(995);
        updatedCredits.GoogleCredits.Should().Be(500);
    }
}
