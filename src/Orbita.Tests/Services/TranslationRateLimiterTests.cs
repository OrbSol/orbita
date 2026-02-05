using FluentAssertions;
using Orbita.Core.Enums;
using Orbita.Infrastructure.Services;

namespace Orbita.Tests.Services;

public class TranslationRateLimiterTests
{
    [Fact]
    public void TryAcquire_FreeTier_AllowsUpTo30PerMinute()
    {
        var limiter = new TranslationRateLimiter();
        ulong guildId = 1;

        for (int i = 0; i < 30; i++)
        {
            limiter.TryAcquire(guildId, PlanTier.Free).Should().BeTrue($"attempt {i + 1} should succeed");
        }

        limiter.TryAcquire(guildId, PlanTier.Free).Should().BeFalse("31st attempt should be rejected");
    }

    [Fact]
    public void TryAcquire_ProTier_AllowsUpTo120PerMinute()
    {
        var limiter = new TranslationRateLimiter();
        ulong guildId = 2;

        for (int i = 0; i < 120; i++)
        {
            limiter.TryAcquire(guildId, PlanTier.Pro).Should().BeTrue();
        }

        limiter.TryAcquire(guildId, PlanTier.Pro).Should().BeFalse("121st attempt should be rejected");
    }

    [Fact]
    public void TryAcquire_DifferentGuilds_HaveIndependentLimits()
    {
        var limiter = new TranslationRateLimiter();

        // Fill guild 1's limit
        for (int i = 0; i < 30; i++)
        {
            limiter.TryAcquire(1, PlanTier.Free);
        }

        // Guild 2 should still be able to acquire
        limiter.TryAcquire(2, PlanTier.Free).Should().BeTrue("different guilds have separate counters");
    }

    [Theory]
    [InlineData(PlanTier.Free, 30)]
    [InlineData(PlanTier.Basic, 60)]
    [InlineData(PlanTier.Pro, 120)]
    [InlineData(PlanTier.Elite, 300)]
    public void TryAcquire_TierLimits_AreCorrect(PlanTier tier, int expectedLimit)
    {
        var limiter = new TranslationRateLimiter();
        ulong guildId = (ulong)tier + 100;

        int successCount = 0;
        for (int i = 0; i < expectedLimit + 10; i++)
        {
            if (limiter.TryAcquire(guildId, tier))
                successCount++;
        }

        successCount.Should().Be(expectedLimit);
    }
}
