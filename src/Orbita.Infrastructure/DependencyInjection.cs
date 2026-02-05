using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Configuration;
using Orbita.Infrastructure.Data;
using Orbita.Infrastructure.Services;
using Orbita.Infrastructure.Services.Providers;
using Polly;
using Polly.Extensions.Http;

namespace Orbita.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrbitaInfrastructure(
        this IServiceCollection services,
        string connectionString,
        IConfiguration configuration)
    {
        services.AddDbContext<OrbitaDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<ITenantResolver, TenantResolver>();
        services.AddScoped<ITranslationRouter, TranslationRouter>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddSingleton<IErrorLogService, ErrorLogService>();
        services.AddSingleton<ITranslationRateLimiter, TranslationRateLimiter>();
        services.AddHostedService<MonthlyQuotaResetService>();

        // Translation provider options
        services.Configure<AzureTranslatorOptions>(configuration.GetSection("TranslationProviders:Azure"));
        services.Configure<GoogleTranslateOptions>(configuration.GetSection("TranslationProviders:Google"));
        services.Configure<DeepLOptions>(configuration.GetSection("TranslationProviders:DeepL"));

        // HttpClient factory with Polly circuit breaker + retry per provider
        var retryPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

        var circuitBreakerPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(60));

        services.AddHttpClient("AzureTranslator")
            .AddPolicyHandler(retryPolicy)
            .AddPolicyHandler(circuitBreakerPolicy);

        services.AddHttpClient("GoogleTranslate")
            .AddPolicyHandler(retryPolicy)
            .AddPolicyHandler(circuitBreakerPolicy);

        services.AddHttpClient("DeepL")
            .AddPolicyHandler(retryPolicy)
            .AddPolicyHandler(circuitBreakerPolicy);

        services.AddHttpClient();

        services.AddSingleton<ITranslationProvider, AzureTranslationProvider>();
        services.AddSingleton<ITranslationProvider, GoogleTranslationProvider>();
        services.AddSingleton<ITranslationProvider, DeepLTranslationProvider>();

        return services;
    }
}
