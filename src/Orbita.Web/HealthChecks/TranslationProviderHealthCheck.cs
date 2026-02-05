using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Orbita.Infrastructure.Configuration;

namespace Orbita.Web.HealthChecks;

public class TranslationProviderHealthCheck : IHealthCheck
{
    private readonly IOptions<AzureTranslatorOptions> _azure;
    private readonly IOptions<GoogleTranslateOptions> _google;
    private readonly IOptions<DeepLOptions> _deepl;

    public TranslationProviderHealthCheck(
        IOptions<AzureTranslatorOptions> azure,
        IOptions<GoogleTranslateOptions> google,
        IOptions<DeepLOptions> deepl)
    {
        _azure = azure;
        _google = google;
        _deepl = deepl;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var data = new Dictionary<string, object>();
        var hasAny = false;

        if (!string.IsNullOrEmpty(_azure.Value.SubscriptionKey))
        {
            data["Azure"] = "Configured";
            hasAny = true;
        }
        else
        {
            data["Azure"] = "Not configured";
        }

        if (!string.IsNullOrEmpty(_google.Value.ApiKey))
        {
            data["Google"] = "Configured";
            hasAny = true;
        }
        else
        {
            data["Google"] = "Not configured";
        }

        if (!string.IsNullOrEmpty(_deepl.Value.ApiKey))
        {
            data["DeepL"] = "Configured";
            hasAny = true;
        }
        else
        {
            data["DeepL"] = "Not configured";
        }

        return Task.FromResult(hasAny
            ? HealthCheckResult.Healthy("At least one translation provider is configured.", data)
            : HealthCheckResult.Degraded("No translation providers configured.", data: data));
    }
}
