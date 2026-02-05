using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orbita.Infrastructure.Data;
using Orbita.Web.Models;

namespace Orbita.Web.Controllers;

[Authorize(Policy = "Admin")]
public class AdminController : Controller
{
    private readonly OrbitaDbContext _db;
    private const int PageSize = 25;

    public AdminController(OrbitaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var today = DateTime.UtcNow.Date;

        var totalTenants = await _db.Tenants.CountAsync();
        var activeTenants = await _db.Tenants.CountAsync(t => t.IsActive);

        var mrr = await _db.TenantSubscriptions
            .Include(s => s.Plan)
            .Where(s => s.Status == Core.Enums.SubscriptionStatus.Active && s.Plan.MonthlyPriceUsd > 0)
            .SumAsync(s => s.Plan.MonthlyPriceUsd);

        var translationsToday = await _db.TranslationLogs
            .CountAsync(t => t.CreatedAt >= today);

        var errorsToday = await _db.ErrorLogs
            .CountAsync(e => e.CreatedAt >= today);

        return View(new AdminIndexViewModel
        {
            TotalTenants = totalTenants,
            ActiveTenants = activeTenants,
            MonthlyRecurringRevenue = mrr,
            TranslationsToday = translationsToday,
            ErrorsToday = errorsToday
        });
    }

    public async Task<IActionResult> Guilds(int page = 1)
    {
        if (page < 1) page = 1;

        var totalCount = await _db.Tenants.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        if (page > totalPages) page = totalPages;

        var now = DateTime.UtcNow;

        var guilds = await _db.Tenants
            .AsNoTracking()
            .Include(t => t.Subscriptions)
                .ThenInclude(s => s.Plan)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var tenantIds = guilds.Select(g => g.Id).ToList();

        var usageCounts = await _db.TenantMonthlyUsages
            .Where(u => tenantIds.Contains(u.TenantId) && u.Year == now.Year && u.Month == now.Month)
            .ToDictionaryAsync(u => u.TenantId, u => u.TranslationCount);

        var model = new AdminGuildsViewModel
        {
            Page = page,
            TotalPages = totalPages,
            Guilds = guilds.Select(t => new AdminGuildRow
            {
                TenantId = t.Id,
                GuildName = t.GuildName,
                DiscordGuildId = t.DiscordGuildId,
                IsActive = t.IsActive,
                PlanName = t.Subscriptions.FirstOrDefault(s => s.Status == Core.Enums.SubscriptionStatus.Active)?.Plan?.Name ?? "Free",
                PlanTier = t.Subscriptions.FirstOrDefault(s => s.Status == Core.Enums.SubscriptionStatus.Active)?.Plan?.Tier ?? Core.Enums.PlanTier.Free,
                TranslationsThisMonth = usageCounts.GetValueOrDefault(t.Id, 0),
                CreatedAt = t.CreatedAt
            }).ToList()
        };

        return View(model);
    }

    [Route("Admin/Guild/{id}")]
    public async Task<IActionResult> Guild(int id)
    {
        var tenant = await _db.Tenants
            .AsNoTracking()
            .Include(t => t.Subscriptions)
                .ThenInclude(s => s.Plan)
            .Include(t => t.PlanState)
            .Include(t => t.CreditBalance)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tenant is null)
            return NotFound();

        var recentAudit = await _db.AuditLogs
            .AsNoTracking()
            .Where(a => a.TenantId == id)
            .OrderByDescending(a => a.CreatedAt)
            .Take(20)
            .Select(a => new AdminAuditEntry
            {
                Action = a.Action,
                Details = a.Details,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        var recentErrors = await _db.ErrorLogs
            .AsNoTracking()
            .Where(e => e.TenantId == id)
            .OrderByDescending(e => e.CreatedAt)
            .Take(20)
            .Select(e => new AdminErrorEntry
            {
                Source = e.Source,
                Message = e.Message,
                CreatedAt = e.CreatedAt
            })
            .ToListAsync();

        var cb = tenant.CreditBalance;
        var totalCredits = cb is not null
            ? cb.RemainingCredits + cb.AzureCredits + cb.GoogleCredits + cb.DeepLCredits
            : 0;

        return View(new AdminGuildDetailViewModel
        {
            TenantId = tenant.Id,
            GuildName = tenant.GuildName,
            DiscordGuildId = tenant.DiscordGuildId,
            IsActive = tenant.IsActive,
            PlanName = tenant.Subscriptions.FirstOrDefault(s => s.Status == Core.Enums.SubscriptionStatus.Active)?.Plan?.Name ?? "Free",
            CharactersUsed = tenant.PlanState?.CharactersUsedThisMonth ?? 0,
            CharactersRemaining = tenant.PlanState?.CharactersRemainingThisMonth ?? 0,
            TotalCredits = totalCredits,
            RecentAudit = recentAudit,
            RecentErrors = recentErrors
        });
    }

    public async Task<IActionResult> Revenue()
    {
        // Subscription revenue by month (active subs * plan price)
        var subs = await _db.TenantSubscriptions
            .AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.Status == Core.Enums.SubscriptionStatus.Active)
            .ToListAsync();

        var currentMrr = subs.Sum(s => s.Plan.MonthlyPriceUsd);

        // Credit purchases by month
        var creditPurchases = await _db.CreditPackPurchases
            .AsNoTracking()
            .GroupBy(c => new { c.PurchasedAt.Year, c.PurchasedAt.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Total = g.Sum(c => c.PriceUsd)
            })
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Month)
            .ToListAsync();

        var months = creditPurchases.Select(c => new AdminRevenueMonth
        {
            Year = c.Year,
            Month = c.Month,
            CreditRevenue = c.Total,
            SubscriptionRevenue = currentMrr // Simplified: uses current MRR
        }).ToList();

        // If no credit purchases yet, show current month
        if (months.Count == 0)
        {
            var now = DateTime.UtcNow;
            months.Add(new AdminRevenueMonth
            {
                Year = now.Year,
                Month = now.Month,
                SubscriptionRevenue = currentMrr,
                CreditRevenue = 0
            });
        }

        return View(new AdminRevenueViewModel
        {
            Months = months,
            TotalSubscriptionRevenue = currentMrr,
            TotalCreditRevenue = creditPurchases.Sum(c => c.Total)
        });
    }
}
