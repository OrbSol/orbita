using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Extensions;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;
using Orbita.Web.Filters;
using Orbita.Web.Models;

namespace Orbita.Web.Controllers;

[Authorize]
[ServiceFilter(typeof(RequireTenantSelectionFilter))]
public class DashboardController : Controller
{
    private readonly OrbitaDbContext _db;
    private readonly IBillingService _billing;
    private const int AuditPageSize = 25;

    public DashboardController(OrbitaDbContext db, IBillingService billing)
    {
        _db = db;
        _billing = billing;
    }

    private int GetTenantId() => int.Parse(HttpContext.Session.GetString("TenantId")!);

    public async Task<IActionResult> Index()
    {
        var tenantId = GetTenantId();

        var tenant = await _db.Tenants
            .AsNoTracking()
            .Include(t => t.Subscriptions)
                .ThenInclude(s => s.Plan)
            .Include(t => t.ModuleSelections)
            .Include(t => t.PlanState)
            .Include(t => t.CreditBalance)
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant == null)
            return RedirectToAction("Select", "Guild");

        var now = DateTime.UtcNow;
        var monthlyUsage = await _db.TenantMonthlyUsages
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Year == now.Year && u.Month == now.Month);

        var translationSub = tenant.Subscriptions
            .FirstOrDefault(s => s.Plan?.Category == PlanCategory.Translation && s.Status == SubscriptionStatus.Active);
        var plan = translationSub?.Plan;
        var planState = tenant.PlanState;

        var model = new DashboardViewModel
        {
            GuildName = tenant.GuildName,
            PlanName = plan?.Name ?? "Free",
            PlanTier = plan?.Tier ?? PlanTier.Free,
            MonthlyCharacterLimit = plan?.MonthlyCharacterLimit ?? 0,
            CharactersUsedThisMonth = planState?.CharactersUsedThisMonth ?? 0,
            CharactersRemainingThisMonth = planState?.CharactersRemainingThisMonth ?? 0,
            CreditBalance = tenant.CreditBalance?.RemainingCredits ?? 0,
            TranslationCountThisMonth = monthlyUsage?.TranslationCount ?? 0
        };

        ViewData["GuildName"] = tenant.GuildName;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        var tenantId = GetTenantId();

        var tenant = await _db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant == null)
            return RedirectToAction("Select", "Guild");

        var settings = await _db.GuildSettings
            .AsNoTracking()
            .Include(gs => gs.ChannelSettings)
            .FirstOrDefaultAsync(gs => gs.TenantId == tenantId);

        var model = new GuildSettingsViewModel
        {
            GuildName = tenant.GuildName,
            TranslationEnabled = settings?.TranslationEnabled ?? false,
            DefaultLanguageCode = settings?.DefaultLanguageCode ?? "en",
            PreferredProvider = settings?.PreferredProvider ?? TranslationProvider.None,
            UseThreadReplies = settings?.UseThreadReplies ?? false,
            UseEmbedMode = settings?.UseEmbedMode ?? false,
            ReactionRolesEnabled = settings?.ReactionRolesEnabled ?? false,
            ExcludedChannels = settings?.ChannelSettings
                .Where(cs => cs.IsExcluded)
                .Select(cs => new ChannelSettingViewModel
                {
                    Id = cs.Id,
                    DiscordChannelId = cs.DiscordChannelId,
                    IsExcluded = cs.IsExcluded
                }).ToList() ?? []
        };

        ViewData["GuildName"] = tenant.GuildName;
        return View(model);
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> Settings(GuildSettingsViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // Validate language code: 2-5 alpha chars
        if (!Regex.IsMatch(model.DefaultLanguageCode ?? "", @"^[a-zA-Z]{2,5}$"))
        {
            ModelState.AddModelError(nameof(model.DefaultLanguageCode), "Language code must be 2-5 alpha characters.");
            return View(model);
        }

        var tenantId = GetTenantId();

        var settings = await _db.GuildSettings
            .FirstOrDefaultAsync(gs => gs.TenantId == tenantId);

        if (settings == null)
            return RedirectToAction("Select", "Guild");

        settings.TranslationEnabled = model.TranslationEnabled;
        settings.DefaultLanguageCode = model.DefaultLanguageCode;
        settings.PreferredProvider = model.PreferredProvider;
        settings.UseThreadReplies = model.UseThreadReplies;
        settings.UseEmbedMode = model.UseEmbedMode;
        settings.ReactionRolesEnabled = model.ReactionRolesEnabled;
        settings.UpdatedAt = DateTime.UtcNow;

        // Add new excluded channel if provided
        if (model.NewExcludedChannelId.HasValue && model.NewExcludedChannelId.Value != 0)
        {
            var existing = await _db.ChannelSettings
                .FirstOrDefaultAsync(cs => cs.GuildSettingsId == settings.Id
                    && cs.DiscordChannelId == model.NewExcludedChannelId.Value);

            if (existing == null)
            {
                _db.ChannelSettings.Add(new Core.Entities.ChannelSettings
                {
                    GuildSettingsId = settings.Id,
                    DiscordChannelId = model.NewExcludedChannelId.Value,
                    TranslationEnabled = false,
                    IsExcluded = true
                });
            }
            else
            {
                existing.IsExcluded = true;
            }
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Settings saved.";
        return RedirectToAction(nameof(Settings));
    }

    [HttpPost]
    public async Task<IActionResult> RemoveChannel(int channelSettingId)
    {
        var tenantId = GetTenantId();

        var channelSetting = await _db.ChannelSettings
            .Include(cs => cs.GuildSettings)
            .FirstOrDefaultAsync(cs => cs.Id == channelSettingId && cs.GuildSettings.TenantId == tenantId);

        if (channelSetting != null)
        {
            _db.ChannelSettings.Remove(channelSetting);
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Settings));
    }

    public async Task<IActionResult> Usage()
    {
        var tenantId = GetTenantId();

        var tenant = await _db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant == null)
            return RedirectToAction("Select", "Guild");

        var usages = await _db.TenantMonthlyUsages
            .AsNoTracking()
            .Where(u => u.TenantId == tenantId)
            .OrderByDescending(u => u.Year)
            .ThenByDescending(u => u.Month)
            .ToListAsync();

        var model = new UsageViewModel
        {
            GuildName = tenant.GuildName,
            Months = usages.Select(u => new UsageMonthRow
            {
                Year = u.Year,
                Month = u.Month,
                CharactersTranslated = u.CharactersTranslated,
                TranslationCount = u.TranslationCount,
                CharactersFromPlan = u.CharactersFromPlan,
                CharactersFromCredits = u.CharactersFromCredits
            }).ToList()
        };

        ViewData["GuildName"] = tenant.GuildName;
        return View(model);
    }

    public async Task<IActionResult> Audit(int page = 1)
    {
        var tenantId = GetTenantId();

        var tenant = await _db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant == null)
            return RedirectToAction("Select", "Guild");

        if (page < 1) page = 1;

        var totalCount = await _db.AuditLogs
            .CountAsync(a => a.TenantId == tenantId);

        var totalPages = (int)Math.Ceiling(totalCount / (double)AuditPageSize);
        if (totalPages < 1) totalPages = 1;
        if (page > totalPages) page = totalPages;

        var entries = await _db.AuditLogs
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * AuditPageSize)
            .Take(AuditPageSize)
            .Select(a => new AuditLogEntry
            {
                Id = a.Id,
                Action = a.Action,
                DiscordUserId = a.DiscordUserId,
                Details = a.Details,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        var model = new AuditLogViewModel
        {
            GuildName = tenant.GuildName,
            Entries = entries,
            Page = page,
            TotalPages = totalPages
        };

        ViewData["GuildName"] = tenant.GuildName;
        return View(model);
    }

    // ========== Glossary Actions ==========

    [HttpGet]
    public async Task<IActionResult> Glossary()
    {
        var tenantId = GetTenantId();
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId);
        if (tenant is null) return RedirectToAction("Select", "Guild");

        var settings = await _db.GuildSettings.AsNoTracking().FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        var terms = await _db.GlossaryTerms
            .AsNoTracking()
            .Where(g => g.GuildSettingsId == settings.Id)
            .OrderBy(g => g.TargetLanguage)
            .ThenBy(g => g.SourceTerm)
            .Select(g => new GlossaryTermEntry
            {
                Id = g.Id,
                SourceTerm = g.SourceTerm,
                TargetTerm = g.TargetTerm,
                TargetLanguage = g.TargetLanguage
            })
            .ToListAsync();

        ViewData["GuildName"] = tenant.GuildName;
        return View(new GlossaryViewModel { GuildName = tenant.GuildName, Terms = terms });
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> AddGlossaryTerm(GlossaryViewModel model)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        if (!string.IsNullOrWhiteSpace(model.NewSourceTerm) && !string.IsNullOrWhiteSpace(model.NewTargetTerm))
        {
            _db.GlossaryTerms.Add(new Core.Entities.GlossaryTerm
            {
                GuildSettingsId = settings.Id,
                SourceTerm = model.NewSourceTerm.Trim(),
                TargetTerm = model.NewTargetTerm.Trim(),
                TargetLanguage = model.NewTargetLanguage?.Trim().ToLowerInvariant() ?? "es"
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Glossary term added.";
        }

        return RedirectToAction(nameof(Glossary));
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> RemoveGlossaryTerm(int glossaryTermId)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        var term = await _db.GlossaryTerms
            .FirstOrDefaultAsync(g => g.Id == glossaryTermId && g.GuildSettingsId == settings.Id);

        if (term is not null)
        {
            _db.GlossaryTerms.Remove(term);
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Glossary));
    }

    // ========== Module Selection Actions ==========

    [HttpGet]
    public async Task<IActionResult> Modules()
    {
        var tenantId = GetTenantId();

        var tenant = await _db.Tenants
            .AsNoTracking()
            .Include(t => t.Subscriptions)
                .ThenInclude(s => s.Plan)
            .Include(t => t.ModuleSelections)
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant is null)
            return RedirectToAction("Select", "Guild");

        var botTier = tenant.GetBotTier();
        var botPlan = tenant.Subscriptions
            .FirstOrDefault(s => s.Plan?.Category == PlanCategory.BotFeatures && s.Status == SubscriptionStatus.Active)?.Plan;
        var maxModules = botPlan?.MaxModules ?? 0;

        var allModules = Enum.GetValues<FeatureModule>().ToList();
        var selectedModules = tenant.GetActiveModules();

        var model = new ModuleSelectionViewModel
        {
            CurrentBotTier = botTier,
            MaxModules = maxModules,
            SelectedModules = selectedModules,
            AvailableModules = allModules,
            IsProTier = botTier >= PlanTier.Elite
        };

        ViewData["GuildName"] = tenant.GuildName;
        ViewData["ActivePage"] = "Modules";
        return View(model);
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> Modules(List<FeatureModule> selectedModules)
    {
        var tenantId = GetTenantId();

        var tenant = await _db.Tenants
            .Include(t => t.Subscriptions)
                .ThenInclude(s => s.Plan)
            .Include(t => t.ModuleSelections)
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant is null)
            return RedirectToAction("Select", "Guild");

        var botTier = tenant.GetBotTier();
        var botPlan = tenant.Subscriptions
            .FirstOrDefault(s => s.Plan?.Category == PlanCategory.BotFeatures && s.Status == SubscriptionStatus.Active)?.Plan;
        var maxModules = botPlan?.MaxModules ?? 0;

        // Pro gets all modules automatically
        if (botTier >= PlanTier.Elite)
        {
            TempData["Info"] = "Pro tier includes all modules.";
            return RedirectToAction(nameof(Modules));
        }

        // Validate count
        if (selectedModules.Count > maxModules)
        {
            TempData["Error"] = $"You can select up to {maxModules} modules with your current plan.";
            return RedirectToAction(nameof(Modules));
        }

        // Clear existing and add new selections
        _db.TenantModuleSelections.RemoveRange(tenant.ModuleSelections);

        foreach (var module in selectedModules.Distinct())
        {
            _db.TenantModuleSelections.Add(new TenantModuleSelection
            {
                TenantId = tenantId,
                Module = module,
                ActivatedAt = DateTime.UtcNow
            });
        }

        _db.AuditLogs.Add(new Core.Entities.AuditLog
        {
            TenantId = tenantId,
            Action = AuditAction.SettingsChanged,
            Details = $"Module selections updated: {string.Join(", ", selectedModules)}",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Module selections saved.";
        return RedirectToAction(nameof(Modules));
    }

    // ========== Billing Actions ==========

    [HttpGet]
    public async Task<IActionResult> Billing()
    {
        var tenantId = GetTenantId();

        var tenant = await _db.Tenants
            .AsNoTracking()
            .Include(t => t.Subscriptions)
                .ThenInclude(s => s.Plan)
                    .ThenInclude(p => p.ModelAllowances)
            .Include(t => t.ModuleSelections)
            .Include(t => t.PlanState)
            .Include(t => t.CreditBalance)
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant == null)
            return RedirectToAction("Select", "Guild");

        var translationSub = tenant.Subscriptions
            .FirstOrDefault(s => s.Plan?.Category == PlanCategory.Translation && s.Status == SubscriptionStatus.Active);
        var botSub = tenant.Subscriptions
            .FirstOrDefault(s => s.Plan?.Category == PlanCategory.BotFeatures && s.Status == SubscriptionStatus.Active);

        var translationPlan = translationSub?.Plan;
        var botPlan = botSub?.Plan;

        var allPlans = await _db.Plans
            .AsNoTracking()
            .Where(p => p.IsActive)
            .Include(p => p.ModelAllowances)
            .OrderBy(p => p.MonthlyPriceUsd)
            .ToListAsync();

        var translationPlans = allPlans.Where(p => p.Category == PlanCategory.Translation).Select(p => new PlanOptionViewModel
        {
            PlanId = p.Id,
            Name = p.Name,
            Tier = p.Tier,
            MonthlyPriceUsd = p.MonthlyPriceUsd,
            MonthlyCharacterLimit = p.MonthlyCharacterLimit,
            SupportsAutoRouting = p.SupportsAutoRouting,
            SupportsFallback = p.SupportsFallback,
            IsCurrent = translationPlan?.Id == p.Id,
            ProviderNames = p.ModelAllowances
                .Where(a => a.IsAllowed)
                .OrderBy(a => a.Priority)
                .Select(a => FormatProviderName(a.Provider))
                .ToList(),
            ProviderCaps = p.ModelAllowances
                .Where(a => a.IsAllowed && a.MonthlyCharacterCap.HasValue)
                .Select(a => $"{FormatProviderName(a.Provider)}: {a.MonthlyCharacterCap.Value:N0} cap")
                .ToList()
        }).ToList();

        var botPlans = allPlans.Where(p => p.Category == PlanCategory.BotFeatures).Select(p => new PlanOptionViewModel
        {
            PlanId = p.Id,
            Name = p.Name,
            Tier = p.Tier,
            MonthlyPriceUsd = p.MonthlyPriceUsd,
            MonthlyCharacterLimit = 0,
            MaxModules = p.MaxModules,
            IsCurrent = botPlan?.Id == p.Id,
            ProviderNames = [],
            ProviderCaps = []
        }).ToList();

        var purchases = await _db.CreditPackPurchases
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .OrderByDescending(c => c.PurchasedAt)
            .Take(20)
            .ToListAsync();

        var creditBalance = tenant.CreditBalance;
        var hasStripe = tenant.Subscriptions.Any(s => !string.IsNullOrEmpty(s.StripeSubscriptionId));

        var model = new BillingViewModel
        {
            GuildName = tenant.GuildName,
            CurrentPlanName = translationPlan?.Name ?? "Free",
            CurrentTier = translationPlan?.Tier ?? PlanTier.Free,
            TranslationPlanName = translationPlan?.Name ?? "Free",
            TranslationTier = translationPlan?.Tier ?? PlanTier.Free,
            TranslationStatus = translationSub?.Status,
            BotPlanName = botPlan?.Name ?? "None",
            BotTier = botPlan?.Tier ?? PlanTier.Free,
            BotStatus = botSub?.Status,
            SubscriptionStatus = translationSub?.Status,
            CharactersUsedThisMonth = tenant.PlanState?.CharactersUsedThisMonth ?? 0,
            CharactersRemainingThisMonth = tenant.PlanState?.CharactersRemainingThisMonth ?? 0,
            MonthlyCharacterLimit = translationPlan?.MonthlyCharacterLimit ?? 0,
            AzureCredits = creditBalance?.AzureCredits ?? 0,
            GoogleCredits = creditBalance?.GoogleCredits ?? 0,
            DeepLCredits = creditBalance?.DeepLCredits ?? 0,
            GenericCredits = creditBalance?.RemainingCredits ?? 0,
            HasStripeSubscription = hasStripe,
            TranslationPlans = translationPlans,
            BotPlans = botPlans,
            Plans = translationPlans.Concat(botPlans).ToList(),
            CreditPacks = GetCreditPackOptions(),
            PurchaseHistory = purchases.Select(p => new CreditPurchaseHistoryItem
            {
                Provider = p.Provider,
                CharacterAmount = p.CharacterAmount,
                PriceUsd = p.PriceUsd,
                PurchasedAt = p.PurchasedAt
            }).ToList()
        };

        ViewData["GuildName"] = tenant.GuildName;
        ViewData["ActivePage"] = "Billing";
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Upgrade(int planId)
    {
        var tenantId = GetTenantId();
        var baseUrl = $"{Request.Scheme}://{Request.Host}";

        var url = await _billing.CreateCheckoutSessionAsync(
            tenantId,
            planId,
            successUrl: $"{baseUrl}/Dashboard/Billing?upgraded=1",
            cancelUrl: $"{baseUrl}/Dashboard/Billing");

        return Redirect(url);
    }

    [HttpPost]
    public async Task<IActionResult> BuyCredits(TranslationProvider provider, long characterAmount, decimal priceUsd)
    {
        var tenantId = GetTenantId();
        var baseUrl = $"{Request.Scheme}://{Request.Host}";

        var url = await _billing.CreateCreditPackCheckoutAsync(
            tenantId,
            provider,
            characterAmount,
            priceUsd,
            successUrl: $"{baseUrl}/Dashboard/Billing?credits=1",
            cancelUrl: $"{baseUrl}/Dashboard/Billing");

        return Redirect(url);
    }

    [HttpPost]
    public async Task<IActionResult> ManageSubscription()
    {
        var tenantId = GetTenantId();
        var baseUrl = $"{Request.Scheme}://{Request.Host}";

        var url = await _billing.CreateCustomerPortalSessionAsync(
            tenantId,
            returnUrl: $"{baseUrl}/Dashboard/Billing");

        return Redirect(url);
    }

    // ========== Welcome/Leave Actions ==========

    [HttpGet]
    public async Task<IActionResult> Welcome()
    {
        var tenantId = GetTenantId();
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId);
        if (tenant is null) return RedirectToAction("Select", "Guild");

        var settings = await _db.GuildSettings.AsNoTracking().FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        ViewData["GuildName"] = tenant.GuildName;
        ViewData["ActivePage"] = "Welcome";
        return View(new WelcomeSettingsViewModel
        {
            GuildName = tenant.GuildName,
            WelcomeChannelId = settings.WelcomeChannelId,
            WelcomeMessage = settings.WelcomeMessage,
            LeaveMessage = settings.LeaveMessage,
            WelcomeEmbedEnabled = settings.WelcomeEmbedEnabled
        });
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> Welcome(WelcomeSettingsViewModel model)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        settings.WelcomeChannelId = model.WelcomeChannelId;
        settings.WelcomeMessage = model.WelcomeMessage;
        settings.LeaveMessage = model.LeaveMessage;
        settings.WelcomeEmbedEnabled = model.WelcomeEmbedEnabled;
        settings.UpdatedAt = DateTime.UtcNow;

        _db.AuditLogs.Add(new Core.Entities.AuditLog
        {
            TenantId = tenantId, Action = AuditAction.SettingsChanged,
            Details = "Welcome/Leave settings updated.", CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Welcome settings saved.";
        return RedirectToAction(nameof(Welcome));
    }

    // ========== Starboard Actions ==========

    [HttpGet]
    public async Task<IActionResult> Starboard()
    {
        var tenantId = GetTenantId();
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId);
        if (tenant is null) return RedirectToAction("Select", "Guild");

        var settings = await _db.GuildSettings.AsNoTracking().FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        ViewData["GuildName"] = tenant.GuildName;
        ViewData["ActivePage"] = "Starboard";
        return View(new StarboardSettingsViewModel
        {
            GuildName = tenant.GuildName,
            StarboardChannelId = settings.StarboardChannelId,
            StarboardThreshold = settings.StarboardThreshold,
            StarboardEmoji = settings.StarboardEmoji
        });
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> Starboard(StarboardSettingsViewModel model)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        settings.StarboardChannelId = model.StarboardChannelId;
        settings.StarboardThreshold = model.StarboardThreshold;
        settings.StarboardEmoji = model.StarboardEmoji;
        settings.UpdatedAt = DateTime.UtcNow;

        _db.AuditLogs.Add(new Core.Entities.AuditLog
        {
            TenantId = tenantId, Action = AuditAction.SettingsChanged,
            Details = "Starboard settings updated.", CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Starboard settings saved.";
        return RedirectToAction(nameof(Starboard));
    }

    // ========== Auto-Mod Actions ==========

    [HttpGet]
    public async Task<IActionResult> AutoMod()
    {
        var tenantId = GetTenantId();
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId);
        if (tenant is null) return RedirectToAction("Select", "Guild");

        var settings = await _db.GuildSettings.AsNoTracking()
            .Include(gs => gs.AutoModRules)
            .FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        ViewData["GuildName"] = tenant.GuildName;
        ViewData["ActivePage"] = "AutoMod";
        return View(new AutoModViewModel
        {
            GuildName = tenant.GuildName,
            AutoModEnabled = settings.AutoModEnabled,
            Rules = settings.AutoModRules.Select(r => new AutoModRuleEntry
            {
                Id = r.Id, Pattern = r.Pattern, IsRegex = r.IsRegex,
                Action = r.Action, Reason = r.Reason, IsEnabled = r.IsEnabled
            }).ToList()
        });
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> AutoMod(AutoModViewModel model)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        settings.AutoModEnabled = model.AutoModEnabled;
        settings.UpdatedAt = DateTime.UtcNow;

        _db.AuditLogs.Add(new Core.Entities.AuditLog
        {
            TenantId = tenantId, Action = AuditAction.SettingsChanged,
            Details = $"Auto-mod {(model.AutoModEnabled ? "enabled" : "disabled")}.", CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Auto-mod settings saved.";
        return RedirectToAction(nameof(AutoMod));
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> AddAutoModRule(AutoModViewModel model)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings
            .Include(gs => gs.AutoModRules)
            .FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        if (!string.IsNullOrWhiteSpace(model.NewPattern))
        {
            _db.AutoModRules.Add(new Core.Entities.AutoModRule
            {
                GuildSettingsId = settings.Id,
                Pattern = model.NewPattern.Trim(),
                IsRegex = model.NewIsRegex,
                Action = model.NewAction,
                Reason = model.NewReason?.Trim(),
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow
            });

            _db.AuditLogs.Add(new Core.Entities.AuditLog
            {
                TenantId = tenantId, Action = AuditAction.AutoModRuleCreated,
                Details = $"Auto-mod rule created: Pattern='{model.NewPattern}'.", CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            TempData["Success"] = "Auto-mod rule added.";
        }

        return RedirectToAction(nameof(AutoMod));
    }

    [HttpPost]
    public async Task<IActionResult> RemoveAutoModRule(int id)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        var rule = await _db.AutoModRules.FirstOrDefaultAsync(r => r.Id == id && r.GuildSettingsId == settings.Id);
        if (rule is not null)
        {
            _db.AutoModRules.Remove(rule);
            _db.AuditLogs.Add(new Core.Entities.AuditLog
            {
                TenantId = tenantId, Action = AuditAction.AutoModRuleDeleted,
                Details = $"Auto-mod rule deleted: Pattern='{rule.Pattern}'.", CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(AutoMod));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleAutoModRule(int id)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        var rule = await _db.AutoModRules.FirstOrDefaultAsync(r => r.Id == id && r.GuildSettingsId == settings.Id);
        if (rule is not null)
        {
            rule.IsEnabled = !rule.IsEnabled;
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(AutoMod));
    }

    // ========== Leveling Actions ==========

    [HttpGet]
    public async Task<IActionResult> Leveling()
    {
        var tenantId = GetTenantId();
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId);
        if (tenant is null) return RedirectToAction("Select", "Guild");

        var settings = await _db.GuildSettings.AsNoTracking()
            .Include(gs => gs.LevelRewards)
            .FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        var topUsers = await _db.UserLevels
            .AsNoTracking()
            .Where(u => u.TenantId == tenantId)
            .OrderByDescending(u => u.XP)
            .Take(20)
            .ToListAsync();

        ViewData["GuildName"] = tenant.GuildName;
        ViewData["ActivePage"] = "Leveling";
        return View(new LevelingViewModel
        {
            GuildName = tenant.GuildName,
            LevelingEnabled = settings.LevelingEnabled,
            LevelUpChannelId = settings.LevelUpChannelId,
            XpPerMessage = settings.XpPerMessage,
            XpCooldownSeconds = settings.XpCooldownSeconds,
            Rewards = settings.LevelRewards.Select(r => new LevelRewardEntry
            {
                Id = r.Id, Level = r.Level, RoleId = r.RoleId, RoleName = r.RoleName
            }).OrderBy(r => r.Level).ToList(),
            Leaderboard = topUsers.Select((u, i) => new LeaderboardEntry
            {
                Username = u.Username, Level = u.Level, XP = u.XP, Rank = i + 1
            }).ToList()
        });
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> Leveling(LevelingViewModel model)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        settings.LevelingEnabled = model.LevelingEnabled;
        settings.LevelUpChannelId = model.LevelUpChannelId;
        settings.XpPerMessage = model.XpPerMessage;
        settings.XpCooldownSeconds = model.XpCooldownSeconds;
        settings.UpdatedAt = DateTime.UtcNow;

        _db.AuditLogs.Add(new Core.Entities.AuditLog
        {
            TenantId = tenantId, Action = AuditAction.SettingsChanged,
            Details = "Leveling settings updated.", CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Leveling settings saved.";
        return RedirectToAction(nameof(Leveling));
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> AddLevelReward(LevelingViewModel model)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        if (model.NewRewardLevel > 0 && model.NewRewardRoleId.HasValue && !string.IsNullOrWhiteSpace(model.NewRewardRoleName))
        {
            _db.LevelRewards.Add(new Core.Entities.LevelReward
            {
                GuildSettingsId = settings.Id,
                Level = model.NewRewardLevel,
                RoleId = model.NewRewardRoleId.Value,
                RoleName = model.NewRewardRoleName.Trim(),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Level reward added.";
        }

        return RedirectToAction(nameof(Leveling));
    }

    [HttpPost]
    public async Task<IActionResult> RemoveLevelReward(int id)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        var reward = await _db.LevelRewards.FirstOrDefaultAsync(r => r.Id == id && r.GuildSettingsId == settings.Id);
        if (reward is not null)
        {
            _db.LevelRewards.Remove(reward);
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Leveling));
    }

    // ========== Custom Commands Actions ==========

    [HttpGet]
    public async Task<IActionResult> CustomCommands()
    {
        var tenantId = GetTenantId();
        var tenant = await _db.Tenants.AsNoTracking()
            .Include(t => t.Subscriptions)
                .ThenInclude(s => s.Plan)
            .Include(t => t.ModuleSelections)
            .FirstOrDefaultAsync(t => t.Id == tenantId);
        if (tenant is null) return RedirectToAction("Select", "Guild");

        var settings = await _db.GuildSettings.AsNoTracking()
            .Include(gs => gs.CustomCommands)
            .FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        var botTier = tenant.GetBotTier();
        var maxCommands = botTier switch
        {
            PlanTier.Basic => 10,
            PlanTier.Pro => 10,
            PlanTier.Elite => int.MaxValue,
            _ => 0
        };

        ViewData["GuildName"] = tenant.GuildName;
        ViewData["ActivePage"] = "CustomCommands";
        return View(new CustomCommandsViewModel
        {
            GuildName = tenant.GuildName,
            CustomCommandsEnabled = settings.CustomCommandsEnabled,
            CommandPrefix = settings.CommandPrefix,
            MaxCommands = maxCommands,
            Commands = settings.CustomCommands.Select(c => new CustomCommandEntry
            {
                Id = c.Id, Trigger = c.Trigger, Response = c.Response,
                IsEmbed = c.IsEmbed, RequiredRoleId = c.RequiredRoleId, UsageCount = c.UsageCount
            }).ToList()
        });
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> CustomCommands(CustomCommandsViewModel model)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        settings.CustomCommandsEnabled = model.CustomCommandsEnabled;
        settings.CommandPrefix = model.CommandPrefix;
        settings.UpdatedAt = DateTime.UtcNow;

        _db.AuditLogs.Add(new Core.Entities.AuditLog
        {
            TenantId = tenantId, Action = AuditAction.SettingsChanged,
            Details = "Custom commands settings updated.", CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Custom commands settings saved.";
        return RedirectToAction(nameof(CustomCommands));
    }

    [HttpPost]
    [EnableRateLimiting("api")]
    public async Task<IActionResult> AddCustomCommand(CustomCommandsViewModel model)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        if (!string.IsNullOrWhiteSpace(model.NewTrigger) && !string.IsNullOrWhiteSpace(model.NewResponse))
        {
            _db.CustomCommands.Add(new Core.Entities.CustomCommand
            {
                GuildSettingsId = settings.Id,
                Trigger = model.NewTrigger.Trim().ToLowerInvariant(),
                Response = model.NewResponse.Trim(),
                IsEmbed = model.NewIsEmbed,
                RequiredRoleId = model.NewRequiredRoleId,
                UsageCount = 0,
                CreatedAt = DateTime.UtcNow
            });

            _db.AuditLogs.Add(new Core.Entities.AuditLog
            {
                TenantId = tenantId, Action = AuditAction.CustomCommandCreated,
                Details = $"Custom command '{model.NewTrigger}' created.", CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            TempData["Success"] = "Custom command added.";
        }

        return RedirectToAction(nameof(CustomCommands));
    }

    [HttpPost]
    public async Task<IActionResult> RemoveCustomCommand(int id)
    {
        var tenantId = GetTenantId();
        var settings = await _db.GuildSettings.FirstOrDefaultAsync(gs => gs.TenantId == tenantId);
        if (settings is null) return RedirectToAction("Select", "Guild");

        var command = await _db.CustomCommands.FirstOrDefaultAsync(c => c.Id == id && c.GuildSettingsId == settings.Id);
        if (command is not null)
        {
            _db.CustomCommands.Remove(command);
            _db.AuditLogs.Add(new Core.Entities.AuditLog
            {
                TenantId = tenantId, Action = AuditAction.CustomCommandDeleted,
                Details = $"Custom command '{command.Trigger}' deleted.", CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(CustomCommands));
    }

    private static string FormatProviderName(TranslationProvider provider) => provider switch
    {
        TranslationProvider.AzureTranslator => "Azure",
        TranslationProvider.GoogleCloudTranslate => "Google",
        TranslationProvider.DeepL => "DeepL",
        _ => provider.ToString()
    };

    private static List<CreditPackOption> GetCreditPackOptions() =>
    [
        // Azure packs
        new() { Provider = TranslationProvider.AzureTranslator, ProviderName = "Azure", CharacterAmount = 100_000, PriceUsd = 3.99m, Label = "100K" },
        new() { Provider = TranslationProvider.AzureTranslator, ProviderName = "Azure", CharacterAmount = 500_000, PriceUsd = 14.99m, Label = "500K" },
        new() { Provider = TranslationProvider.AzureTranslator, ProviderName = "Azure", CharacterAmount = 2_000_000, PriceUsd = 49.99m, Label = "2M" },
        // Google packs
        new() { Provider = TranslationProvider.GoogleCloudTranslate, ProviderName = "Google", CharacterAmount = 100_000, PriceUsd = 5.99m, Label = "100K" },
        new() { Provider = TranslationProvider.GoogleCloudTranslate, ProviderName = "Google", CharacterAmount = 500_000, PriceUsd = 19.99m, Label = "500K" },
        new() { Provider = TranslationProvider.GoogleCloudTranslate, ProviderName = "Google", CharacterAmount = 2_000_000, PriceUsd = 69.99m, Label = "2M" },
        // DeepL packs
        new() { Provider = TranslationProvider.DeepL, ProviderName = "DeepL", CharacterAmount = 100_000, PriceUsd = 6.99m, Label = "100K" },
        new() { Provider = TranslationProvider.DeepL, ProviderName = "DeepL", CharacterAmount = 500_000, PriceUsd = 24.99m, Label = "500K" },
        new() { Provider = TranslationProvider.DeepL, ProviderName = "DeepL", CharacterAmount = 2_000_000, PriceUsd = 89.99m, Label = "2M" },
    ];
}
