using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Infrastructure.Data;

namespace Orbita.AdminWorker.Handlers;

public class GuildEventHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<GuildEventHandler> _logger;

    private const int FreePlanId = 1;

    public GuildEventHandler(IServiceProvider serviceProvider, ILogger<GuildEventHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task HandleGuildAvailableAsync(SocketGuild guild)
    {
        await EnsureTenantProvisionedAsync(guild);
    }

    public async Task HandleJoinedGuildAsync(SocketGuild guild)
    {
        await EnsureTenantProvisionedAsync(guild);
    }

    public async Task HandleLeftGuildAsync(SocketGuild guild)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var tenant = await db.Tenants
                .FirstOrDefaultAsync(t => t.DiscordGuildId == guild.Id);

            if (tenant is null)
                return;

            tenant.IsActive = false;
            tenant.UpdatedAt = DateTime.UtcNow;

            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                Action = AuditAction.BotRemovedFromGuild,
                Details = $"Bot removed from guild '{guild.Name}' ({guild.Id})."
            });

            await db.SaveChangesAsync();
            _logger.LogInformation("Deactivated tenant for guild {GuildId} ({GuildName}).", guild.Id, guild.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling LeftGuild for {GuildId}.", guild.Id);
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<Orbita.Core.Interfaces.IErrorLogService>();
                await errorLogService.LogErrorAsync("GuildEventHandler.LeftGuild", ex.Message, ex.StackTrace, $"GuildId={guild.Id}");
            }
            catch { }
        }
    }

    private async Task EnsureTenantProvisionedAsync(SocketGuild guild)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var existingTenant = await db.Tenants
                .FirstOrDefaultAsync(t => t.DiscordGuildId == guild.Id);

            if (existingTenant is not null)
            {
                // Re-activate if previously deactivated
                if (!existingTenant.IsActive)
                {
                    existingTenant.IsActive = true;
                    existingTenant.UpdatedAt = DateTime.UtcNow;
                    await db.SaveChangesAsync();
                    _logger.LogInformation("Re-activated tenant for guild {GuildId}.", guild.Id);
                }
                return;
            }

            // Load the Free plan to get its character limit
            var freePlan = await db.Plans.FirstOrDefaultAsync(p => p.Id == FreePlanId);
            if (freePlan is null)
            {
                _logger.LogError("Free plan (Id={PlanId}) not found. Cannot auto-provision.", FreePlanId);
                return;
            }

            var now = DateTime.UtcNow;
            var firstOfNextMonth = new DateTime(now.Year, now.Month, 1).AddMonths(1);

            var tenant = new Tenant
            {
                DiscordGuildId = guild.Id,
                GuildName = guild.Name,
                GuildIconUrl = guild.IconUrl,
                IsActive = true
            };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync(); // Get tenant ID

            var guildSettings = new GuildSettings
            {
                TenantId = tenant.Id,
                DiscordGuildId = guild.Id,
                DefaultLanguageCode = "en",
                TranslationEnabled = true,
                ReactionRolesEnabled = false
            };
            db.GuildSettings.Add(guildSettings);

            var subscription = new TenantSubscription
            {
                TenantId = tenant.Id,
                PlanId = FreePlanId,
                Status = SubscriptionStatus.Active,
                CurrentPeriodStart = now,
                CurrentPeriodEnd = firstOfNextMonth
            };
            db.TenantSubscriptions.Add(subscription);

            var planState = new TenantPlanState
            {
                TenantId = tenant.Id,
                PlanId = FreePlanId,
                CharactersUsedThisMonth = 0,
                CharactersRemainingThisMonth = freePlan.MonthlyCharacterLimit,
                MonthResetDate = firstOfNextMonth
            };
            db.TenantPlanStates.Add(planState);

            var creditBalance = new TenantCreditBalance
            {
                TenantId = tenant.Id,
                RemainingCredits = 0
            };
            db.TenantCreditBalances.Add(creditBalance);

            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                Action = AuditAction.BotAddedToGuild,
                Details = $"Auto-provisioned tenant for guild '{guild.Name}' ({guild.Id}) with Free plan."
            });

            await db.SaveChangesAsync();
            _logger.LogInformation("Auto-provisioned tenant {TenantId} for guild {GuildId} ({GuildName}) with Free plan.",
                tenant.Id, guild.Id, guild.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error auto-provisioning tenant for guild {GuildId}.", guild.Id);
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<Orbita.Core.Interfaces.IErrorLogService>();
                await errorLogService.LogErrorAsync("GuildEventHandler.Provision", ex.Message, ex.StackTrace, $"GuildId={guild.Id}");
            }
            catch { }
        }
    }
}
