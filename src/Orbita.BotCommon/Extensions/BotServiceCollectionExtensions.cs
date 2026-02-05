using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orbita.BotCommon.Configuration;
using Orbita.BotCommon.Factories;
using Orbita.BotCommon.Services;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure;

namespace Orbita.BotCommon.Extensions;

public static class BotServiceCollectionExtensions
{
    public static IServiceCollection AddDiscordClient(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionString)
    {
        services.AddOrbitaInfrastructure(connectionString, configuration);

        services.Configure<BotWorkerOptions>(
            configuration.GetSection(BotWorkerOptions.SectionName));

        var logLevel = configuration.GetValue<string>("Discord:LogLevel") ?? "Info";
        var severity = logLevel.ToLowerInvariant() switch
        {
            "critical" => LogSeverity.Critical,
            "error" => LogSeverity.Error,
            "warning" => LogSeverity.Warning,
            "info" => LogSeverity.Info,
            "verbose" => LogSeverity.Verbose,
            "debug" => LogSeverity.Debug,
            _ => LogSeverity.Info
        };

        services.AddSingleton(_ => DiscordClientFactory.Create(severity));
        services.AddSingleton<IWebhookService, DiscordWebhookService>();
        services.AddSingleton<ILogChannelService, LogChannelService>();

        return services;
    }
}
