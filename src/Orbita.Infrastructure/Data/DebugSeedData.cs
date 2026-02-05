using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Orbita.Core.Entities;
using Orbita.Core.Enums;

namespace Orbita.Infrastructure.Data;

public static class DebugSeedData
{
    public static async Task SeedAsync(OrbitaDbContext db, ILogger logger)
    {
        // Ensure Free plan exists
        var freePlan = await db.Plans.FirstOrDefaultAsync(p => p.Tier == PlanTier.Free);
        if (freePlan is null)
        {
            freePlan = new Plan
            {
                Name = "Free",
                Tier = PlanTier.Free,
                MonthlyCharacterLimit = 50_000,
                SupportsAutoRouting = false,
                SupportsFallback = false,
                MonthlyPriceUsd = 0,
                IsActive = true
            };
            db.Plans.Add(freePlan);
            await db.SaveChangesAsync();

            db.PlanModelAllowances.Add(new PlanModelAllowance
            {
                PlanId = freePlan.Id,
                Provider = TranslationProvider.AzureTranslator,
                IsAllowed = true,
                Priority = 1,
                MonthlyCharacterCap = 50_000
            });
            await db.SaveChangesAsync();
            logger.LogInformation("Debug seed: Created Free plan (Id={PlanId}).", freePlan.Id);
        }

        // Ensure test tenant exists (GuildId=1)
        const ulong testGuildId = 1;
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.DiscordGuildId == testGuildId);
        if (tenant is not null)
        {
            logger.LogInformation("Debug seed: Test tenant already exists (Id={TenantId}).", tenant.Id);
            return;
        }

        tenant = new Tenant
        {
            DiscordGuildId = testGuildId,
            GuildName = "Debug Test Server",
            IsActive = true
        };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        var firstOfNextMonth = new DateTime(now.Year, now.Month, 1).AddMonths(1);

        db.GuildSettings.Add(new GuildSettings
        {
            TenantId = tenant.Id,
            DiscordGuildId = testGuildId,
            DefaultLanguageCode = "en",
            TranslationEnabled = true,
            ReactionRolesEnabled = false
        });

        db.TenantSubscriptions.Add(new TenantSubscription
        {
            TenantId = tenant.Id,
            PlanId = freePlan.Id,
            Status = SubscriptionStatus.Active,
            CurrentPeriodStart = now,
            CurrentPeriodEnd = firstOfNextMonth,
            CreatedAt = now,
            UpdatedAt = now
        });

        db.TenantPlanStates.Add(new TenantPlanState
        {
            TenantId = tenant.Id,
            PlanId = freePlan.Id,
            CharactersUsedThisMonth = 0,
            CharactersRemainingThisMonth = freePlan.MonthlyCharacterLimit,
            MonthResetDate = firstOfNextMonth
        });

        db.TenantCreditBalances.Add(new TenantCreditBalance
        {
            TenantId = tenant.Id,
            RemainingCredits = 0,
            UpdatedAt = now
        });

        db.TenantUsers.Add(new TenantUser
        {
            TenantId = tenant.Id,
            DiscordUserId = 000000000000000001,
            Username = "DevUser",
            IsOwner = true,
            IsAdmin = true,
            JoinedAt = now
        });

        await db.SaveChangesAsync();
        logger.LogInformation("Debug seed: Created test tenant {TenantId} with GuildId={GuildId}.", tenant.Id, testGuildId);
    }
}
