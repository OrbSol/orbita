using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orbita.Core.Enums;
using Orbita.Infrastructure.Data;

namespace Orbita.Web.Controllers;

[ApiController]
[Route("api/lagrange")]
[Authorize(AuthenticationSchemes = "ApiKey")]
public class LagrangeMetricsController : ControllerBase
{
    private readonly OrbitaDbContext _db;

    public LagrangeMetricsController(OrbitaDbContext db)
    {
        _db = db;
    }

    [HttpGet("metrics")]
    public async Task<IActionResult> GetMetrics()
    {
        var now = DateTime.UtcNow;
        var todayStart = now.Date;

        var totalTenants = await _db.Tenants.CountAsync();
        var activeTenants = await _db.Tenants.CountAsync(t => t.IsActive);

        var translationsToday = await _db.TranslationLogs
            .CountAsync(t => t.CreatedAt >= todayStart);

        var errorsToday = await _db.ErrorLogs
            .CountAsync(e => e.CreatedAt >= todayStart);

        var subscriptionsByTier = await _db.TenantSubscriptions
            .Where(s => s.Status == SubscriptionStatus.Active)
            .Include(s => s.Plan)
            .GroupBy(s => s.Plan.Tier)
            .Select(g => new { Tier = g.Key.ToString(), Count = g.Count() })
            .ToListAsync();

        var mrr = await _db.TenantSubscriptions
            .Where(s => s.Status == SubscriptionStatus.Active)
            .Include(s => s.Plan)
            .SumAsync(s => s.Plan.MonthlyPriceUsd);

        return Ok(new
        {
            TotalTenants = totalTenants,
            ActiveTenants = activeTenants,
            TranslationsToday = translationsToday,
            ErrorsToday = errorsToday,
            MonthlyRecurringRevenue = mrr,
            SubscriptionsByTier = subscriptionsByTier
        });
    }

    [HttpGet("errors")]
    public async Task<IActionResult> GetErrors([FromQuery] int limit = 50)
    {
        limit = Math.Clamp(limit, 1, 200);

        var errors = await _db.ErrorLogs
            .AsNoTracking()
            .OrderByDescending(e => e.CreatedAt)
            .Take(limit)
            .Select(e => new
            {
                e.Id,
                e.TenantId,
                e.Source,
                e.Message,
                e.Context,
                e.CreatedAt
            })
            .ToListAsync();

        return Ok(errors);
    }

    [HttpGet("security-events")]
    public async Task<IActionResult> GetSecurityEvents()
    {
        var since = DateTime.UtcNow.AddHours(-24);

        // Rate limit abuse: guilds with excessive translation attempts
        var rateLimitAbuse = await _db.TranslationLogs
            .Where(t => t.CreatedAt >= since)
            .GroupBy(t => t.DiscordGuildId)
            .Select(g => new { GuildId = g.Key, Count = g.Count() })
            .Where(g => g.Count > 500)
            .OrderByDescending(g => g.Count)
            .ToListAsync();

        // Auth failures: error logs related to auth
        var authFailures = await _db.ErrorLogs
            .Where(e => e.CreatedAt >= since && e.Source.Contains("Auth"))
            .CountAsync();

        // Recent high-volume errors
        var errorSpikes = await _db.ErrorLogs
            .Where(e => e.CreatedAt >= since)
            .GroupBy(e => e.Source)
            .Select(g => new { Source = g.Key, Count = g.Count() })
            .Where(g => g.Count > 10)
            .OrderByDescending(g => g.Count)
            .ToListAsync();

        return Ok(new
        {
            RateLimitAbuse = rateLimitAbuse,
            AuthFailuresLast24h = authFailures,
            ErrorSpikes = errorSpikes
        });
    }
}
