using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;

namespace Orbita.Infrastructure.Services;

public class TranslationRouter : ITranslationRouter
{
    private readonly OrbitaDbContext _db;
    private readonly IEnumerable<ITranslationProvider> _providers;
    private readonly ILogger<TranslationRouter> _logger;

    public TranslationRouter(
        OrbitaDbContext db,
        IEnumerable<ITranslationProvider> providers,
        ILogger<TranslationRouter> logger)
    {
        _db = db;
        _providers = providers;
        _logger = logger;
    }

    public async Task<TranslationResult> TranslateAsync(
        int tenantId,
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default)
    {
        var planState = await _db.TenantPlanStates
            .Include(ps => ps.Plan)
                .ThenInclude(p => p.ModelAllowances)
            .FirstOrDefaultAsync(ps => ps.TenantId == tenantId, cancellationToken);

        if (planState is null)
        {
            return new TranslationResult("", "", 0, TranslationProvider.None, 0, false, "No plan state found for tenant.");
        }

        var creditBalance = await _db.TenantCreditBalances
            .FirstOrDefaultAsync(cb => cb.TenantId == tenantId, cancellationToken);

        var charCount = text.Length;
        bool useCredits = false;

        // Check plan quota first
        if (planState.CharactersRemainingThisMonth < charCount)
        {
            // Check credit balance as fallback (total of all provider credits)
            var totalCredits = creditBalance is not null
                ? creditBalance.AzureCredits + creditBalance.GoogleCredits + creditBalance.DeepLCredits + creditBalance.RemainingCredits
                : 0;

            if (totalCredits >= charCount)
            {
                useCredits = true;
            }
            else
            {
                return new TranslationResult("", "", charCount, TranslationProvider.None, 0, false,
                    "Translation quota exceeded. No plan characters or credits remaining.");
            }
        }

        // Get allowed providers ordered by priority
        var allowedProviders = planState.Plan.ModelAllowances
            .Where(a => a.IsAllowed)
            .OrderBy(a => a.Priority)
            .ToList();

        if (allowedProviders.Count == 0)
        {
            return new TranslationResult("", "", charCount, TranslationProvider.None, 0, false,
                "No translation providers are allowed for this plan.");
        }

        // Check per-provider caps and filter out providers that have exceeded their monthly cap
        var now = DateTime.UtcNow;
        var providerUsageThisMonth = await _db.TranslationLogs
            .Where(tl => tl.TenantId == tenantId
                && tl.CreatedAt.Year == now.Year
                && tl.CreatedAt.Month == now.Month
                && tl.Success)
            .GroupBy(tl => tl.ProviderUsed)
            .Select(g => new { Provider = g.Key, TotalChars = g.Sum(tl => (long)tl.CharacterCount) })
            .ToDictionaryAsync(x => x.Provider, x => x.TotalChars, cancellationToken);

        var availableProviders = new List<PlanModelAllowance>();
        foreach (var allowance in allowedProviders)
        {
            if (allowance.MonthlyCharacterCap.HasValue)
            {
                providerUsageThisMonth.TryGetValue(allowance.Provider.ToString(), out var usedForProvider);
                if (usedForProvider + charCount > allowance.MonthlyCharacterCap.Value)
                {
                    _logger.LogInformation("Provider {Provider} cap exceeded ({Used}/{Cap}) for tenant {TenantId}.",
                        allowance.Provider, usedForProvider, allowance.MonthlyCharacterCap.Value, tenantId);
                    continue;
                }
            }
            availableProviders.Add(allowance);
        }

        if (availableProviders.Count == 0)
        {
            // All providers have exceeded their caps — check if credits can cover a provider
            if (useCredits || (creditBalance is not null && HasProviderCredits(creditBalance, charCount)))
            {
                useCredits = true;
                availableProviders = allowedProviders; // Credits bypass provider caps
            }
            else
            {
                return new TranslationResult("", "", charCount, TranslationProvider.None, 0, false,
                    "All provider character caps exceeded for this month.");
            }
        }

        // Try providers in priority order (fallback only for plans that support it)
        var providersToTry = planState.Plan.SupportsFallback
            ? availableProviders
            : availableProviders.Take(1).ToList();

        TranslationResult? lastResult = null;

        foreach (var allowance in providersToTry)
        {
            var provider = _providers.FirstOrDefault(p => p.ProviderType == allowance.Provider);
            if (provider is null)
            {
                _logger.LogWarning("Provider {Provider} is allowed but not registered.", allowance.Provider);
                continue;
            }

            var result = await provider.TranslateAsync(text, targetLanguage, sourceLanguage, cancellationToken);
            lastResult = result;

            if (result.Success)
            {
                // Apply glossary replacements
                var glossaryTerms = await _db.GlossaryTerms
                    .Where(g => g.GuildSettings.TenantId == tenantId && g.TargetLanguage == targetLanguage)
                    .ToListAsync(cancellationToken);

                var translatedText = result.TranslatedText;
                foreach (var term in glossaryTerms)
                {
                    translatedText = translatedText.Replace(term.SourceTerm, term.TargetTerm, StringComparison.OrdinalIgnoreCase);
                }

                if (translatedText != result.TranslatedText)
                {
                    result = result with { TranslatedText = translatedText };
                }

                // Deduct usage
                if (useCredits)
                {
                    DeductProviderCredits(creditBalance!, allowance.Provider, charCount);
                    creditBalance!.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    planState.CharactersUsedThisMonth += charCount;
                    planState.CharactersRemainingThisMonth -= charCount;
                }

                // Update monthly usage
                var monthlyUsage = await _db.TenantMonthlyUsages
                    .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Year == now.Year && u.Month == now.Month, cancellationToken);

                if (monthlyUsage is null)
                {
                    monthlyUsage = new TenantMonthlyUsage
                    {
                        TenantId = tenantId,
                        Year = now.Year,
                        Month = now.Month
                    };
                    _db.TenantMonthlyUsages.Add(monthlyUsage);
                }

                monthlyUsage.CharactersTranslated += charCount;
                monthlyUsage.TranslationCount++;
                if (useCredits)
                    monthlyUsage.CharactersFromCredits += charCount;
                else
                    monthlyUsage.CharactersFromPlan += charCount;

                await _db.SaveChangesAsync(cancellationToken);

                return result;
            }

            _logger.LogWarning("Provider {Provider} failed: {Error}. Trying next.", allowance.Provider, result.ErrorMessage);
        }

        return lastResult ?? new TranslationResult("", "", charCount, TranslationProvider.None, 0, false,
            "All providers failed.");
    }

    private static bool HasProviderCredits(TenantCreditBalance balance, int charCount)
    {
        return balance.AzureCredits >= charCount
            || balance.GoogleCredits >= charCount
            || balance.DeepLCredits >= charCount
            || balance.RemainingCredits >= charCount;
    }

    private static void DeductProviderCredits(TenantCreditBalance balance, TranslationProvider provider, int charCount)
    {
        switch (provider)
        {
            case TranslationProvider.AzureTranslator when balance.AzureCredits >= charCount:
                balance.AzureCredits -= charCount;
                break;
            case TranslationProvider.GoogleCloudTranslate when balance.GoogleCredits >= charCount:
                balance.GoogleCredits -= charCount;
                break;
            case TranslationProvider.DeepL when balance.DeepLCredits >= charCount:
                balance.DeepLCredits -= charCount;
                break;
            default:
                // Fall back to generic credits pool
                balance.RemainingCredits -= charCount;
                break;
        }
    }
}
