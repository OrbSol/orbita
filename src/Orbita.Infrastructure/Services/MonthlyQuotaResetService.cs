using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orbita.Core.Enums;
using Orbita.Infrastructure.Data;

namespace Orbita.Infrastructure.Services;

public class MonthlyQuotaResetService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MonthlyQuotaResetService> _logger;

    public MonthlyQuotaResetService(IServiceProvider serviceProvider, ILogger<MonthlyQuotaResetService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MonthlyQuotaResetService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ResetExpiredQuotasAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during monthly quota reset.");
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    private async Task ResetExpiredQuotasAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

        var now = DateTime.UtcNow;

        // Get plan states that need reset, excluding Free tier (one-time allocation)
        var expiredStates = await db.TenantPlanStates
            .Include(ps => ps.Plan)
            .Where(ps => ps.MonthResetDate <= now && ps.Plan.Tier != PlanTier.Free)
            .ToListAsync(cancellationToken);

        if (expiredStates.Count == 0)
            return;

        _logger.LogInformation("Resetting quotas for {Count} tenants.", expiredStates.Count);

        foreach (var state in expiredStates)
        {
            state.CharactersUsedThisMonth = 0;
            state.CharactersRemainingThisMonth = state.Plan.MonthlyCharacterLimit;
            state.MonthResetDate = new DateTime(now.Year, now.Month, 1).AddMonths(1);
        }

        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Quota reset complete for {Count} tenants.", expiredStates.Count);
    }
}
