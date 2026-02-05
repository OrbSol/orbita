using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Orbita.Infrastructure.Data;
using Orbita.Web.Filters;

namespace Orbita.Web.Controllers;

[Authorize]
[ServiceFilter(typeof(RequireTenantSelectionFilter))]
[EnableRateLimiting("api")]
[Route("api/metrics")]
[ApiController]
public class MetricsController : ControllerBase
{
    private readonly OrbitaDbContext _db;

    public MetricsController(OrbitaDbContext db)
    {
        _db = db;
    }

    private int GetTenantId() =>
        int.Parse(HttpContext.Session.GetString("TenantId")!);

    [HttpGet("translations")]
    public async Task<IActionResult> GetTranslations([FromQuery] int days = 30)
    {
        var tenantId = GetTenantId();
        var since = DateTime.UtcNow.AddDays(-days);

        var data = await _db.TranslationLogs
            .Where(t => t.TenantId == tenantId && t.CreatedAt >= since)
            .GroupBy(t => t.ProviderUsed)
            .Select(g => new
            {
                Provider = g.Key,
                Count = g.Count(),
                TotalCharacters = g.Sum(t => t.CharacterCount),
                SuccessCount = g.Count(t => t.Success),
                FailureCount = g.Count(t => !t.Success),
                AvgLatencyMs = (int)g.Average(t => t.LatencyMs)
            })
            .ToListAsync();

        return Ok(data);
    }

    [HttpGet("usage")]
    public async Task<IActionResult> GetUsage()
    {
        var tenantId = GetTenantId();

        var planState = await _db.TenantPlanStates
            .Include(ps => ps.Plan)
            .FirstOrDefaultAsync(ps => ps.TenantId == tenantId);

        var creditBalance = await _db.TenantCreditBalances
            .FirstOrDefaultAsync(cb => cb.TenantId == tenantId);

        return Ok(new
        {
            Plan = planState != null ? new
            {
                planState.Plan?.Name,
                planState.CharactersUsedThisMonth,
                planState.CharactersRemainingThisMonth,
                planState.MonthResetDate
            } : null,
            Credits = creditBalance != null ? new
            {
                creditBalance.RemainingCredits,
                creditBalance.AzureCredits,
                creditBalance.GoogleCredits,
                creditBalance.DeepLCredits,
                Total = creditBalance.RemainingCredits + creditBalance.AzureCredits
                    + creditBalance.GoogleCredits + creditBalance.DeepLCredits
            } : null
        });
    }

    [HttpGet("errors")]
    public async Task<IActionResult> GetErrors([FromQuery] int limit = 50)
    {
        var tenantId = GetTenantId();

        var errors = await _db.ErrorLogs
            .Where(e => e.TenantId == tenantId)
            .OrderByDescending(e => e.CreatedAt)
            .Take(limit)
            .Select(e => new
            {
                e.Id,
                e.Source,
                e.Message,
                e.Context,
                e.CreatedAt
            })
            .ToListAsync();

        return Ok(errors);
    }
}
