using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Services;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Services;

public class TranslationRouterTests
{
    private readonly Mock<ILogger<TranslationRouter>> _logger = new();

    private static ITranslationProvider CreateMockProvider(TranslationProvider type, bool success = true, string translatedText = "translated")
    {
        var mock = new Mock<ITranslationProvider>();
        mock.Setup(p => p.ProviderType).Returns(type);
        mock.Setup(p => p.TranslateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TranslationResult(
                translatedText, "en", translatedText.Length, type, 50, success,
                success ? null : "Provider error"));
        return mock.Object;
    }

    [Fact]
    public async Task TranslateAsync_WithQuota_DeductsFromPlan()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, planState, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        var providers = new[] { CreateMockProvider(TranslationProvider.AzureTranslator) };
        var router = new TranslationRouter(db, providers, _logger.Object);

        var result = await router.TranslateAsync(tenant.Id, "hello", "es");

        result.Success.Should().BeTrue();
        result.TranslatedText.Should().Be("translated");

        var updatedState = db.TenantPlanStates.First(ps => ps.TenantId == tenant.Id);
        updatedState.CharactersUsedThisMonth.Should().Be(5);
        updatedState.CharactersRemainingThisMonth.Should().Be(50_000 - 5);
    }

    [Fact]
    public async Task TranslateAsync_QuotaExhausted_FallsBackToCredits()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, planState, credits) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        planState.CharactersRemainingThisMonth = 0;
        planState.CharactersUsedThisMonth = 50_000;
        credits.AzureCredits = 10_000;
        db.SaveChanges();

        var providers = new[] { CreateMockProvider(TranslationProvider.AzureTranslator) };
        var router = new TranslationRouter(db, providers, _logger.Object);

        var result = await router.TranslateAsync(tenant.Id, "hello", "es");

        result.Success.Should().BeTrue();

        var updatedCredits = db.TenantCreditBalances.First(cb => cb.TenantId == tenant.Id);
        updatedCredits.AzureCredits.Should().Be(10_000 - 5);
    }

    [Fact]
    public async Task TranslateAsync_NoQuotaNoCredits_ReturnsError()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, planState, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        planState.CharactersRemainingThisMonth = 0;
        planState.CharactersUsedThisMonth = 50_000;
        db.SaveChanges();

        var providers = new[] { CreateMockProvider(TranslationProvider.AzureTranslator) };
        var router = new TranslationRouter(db, providers, _logger.Object);

        var result = await router.TranslateAsync(tenant.Id, "hello", "es");

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("quota exceeded");
    }

    [Fact]
    public async Task TranslateAsync_ProviderFails_FallsBackToNext()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedProPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        var failingAzure = CreateMockProvider(TranslationProvider.AzureTranslator, success: false);
        var workingGoogle = CreateMockProvider(TranslationProvider.GoogleCloudTranslate, success: true, translatedText: "google-result");
        var providers = new[] { failingAzure, workingGoogle };
        var router = new TranslationRouter(db, providers, _logger.Object);

        var result = await router.TranslateAsync(tenant.Id, "hello", "es");

        result.Success.Should().BeTrue();
        result.ProviderUsed.Should().Be(TranslationProvider.GoogleCloudTranslate);
        result.TranslatedText.Should().Be("google-result");
    }

    [Fact]
    public async Task TranslateAsync_ProviderCapExceeded_SkipsProvider()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);

        // Add translation logs that exhaust the Azure cap
        for (int i = 0; i < 10; i++)
        {
            db.TranslationLogs.Add(new TranslationLog
            {
                TenantId = tenant.Id,
                DiscordGuildId = 1,
                DiscordChannelId = 1,
                DiscordUserId = 1,
                SourceLanguage = "en",
                TargetLanguage = "es",
                CharacterCount = 5_000,
                ProviderUsed = TranslationProvider.AzureTranslator.ToString(),
                Success = true,
                CreatedAt = DateTime.UtcNow
            });
        }
        db.SaveChanges();

        var providers = new[] { CreateMockProvider(TranslationProvider.AzureTranslator) };
        var router = new TranslationRouter(db, providers, _logger.Object);

        var result = await router.TranslateAsync(tenant.Id, "hello", "es");

        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task TranslateAsync_AppliesGlossaryReplacements()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedFreePlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithPlan(db, plan);
        var settings = TestDataSeeder.SeedGuildSettings(db, tenant.Id);

        db.GlossaryTerms.Add(new GlossaryTerm
        {
            GuildSettingsId = settings.Id,
            SourceTerm = "translated",
            TargetTerm = "REPLACED",
            TargetLanguage = "es"
        });
        db.SaveChanges();

        var providers = new[] { CreateMockProvider(TranslationProvider.AzureTranslator, translatedText: "this is translated text") };
        var router = new TranslationRouter(db, providers, _logger.Object);

        var result = await router.TranslateAsync(tenant.Id, "this is original text", "es");

        result.Success.Should().BeTrue();
        result.TranslatedText.Should().Contain("REPLACED");
    }
}
