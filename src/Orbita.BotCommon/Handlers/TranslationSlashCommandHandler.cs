using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;

namespace Orbita.BotCommon.Handlers;

public class TranslationSlashCommandHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TranslationSlashCommandHandler> _logger;

    public TranslationSlashCommandHandler(
        IServiceProvider serviceProvider,
        ILogger<TranslationSlashCommandHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task HandleSlashCommandAsync(SocketSlashCommand command)
    {
        try
        {
            switch (command.Data.Name)
            {
                case "orbita-translate":
                    await HandleTranslateAsync(command);
                    break;
                case "orbita-translate-thread":
                    await HandleTranslateThreadAsync(command);
                    break;
                case "orbita-language":
                    await HandleLanguageAsync(command);
                    break;
                case "orbita-live-stats":
                    await HandleLiveStatsAsync(command);
                    break;
                default:
                    return; // Not our command — ignore
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling slash command {Command}", command.Data.Name);
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<IErrorLogService>();
                await errorLogService.LogErrorAsync(
                    source: "TranslationSlashCommandHandler",
                    message: ex.Message,
                    stackTrace: ex.StackTrace,
                    context: $"Command={command.Data.Name}, GuildId={command.GuildId}");
            }
            catch { }
            await command.RespondAsync("An error occurred processing your command.", ephemeral: true);
        }
    }

    private async Task HandleTranslateAsync(SocketSlashCommand command)
    {
        if (command.GuildId is not { } guildId)
        {
            await command.RespondAsync("This command can only be used in a server.", ephemeral: true);
            return;
        }

        var text = command.Data.Options.FirstOrDefault(o => o.Name == "text")?.Value as string;
        var language = command.Data.Options.FirstOrDefault(o => o.Name == "language")?.Value as string;

        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(language))
        {
            await command.RespondAsync("Both text and language are required.", ephemeral: true);
            return;
        }

        await command.DeferAsync();

        using var scope = _serviceProvider.CreateScope();
        var tenantResolver = scope.ServiceProvider.GetRequiredService<ITenantResolver>();
        var translationRouter = scope.ServiceProvider.GetRequiredService<ITranslationRouter>();

        var tenant = await tenantResolver.ResolveByGuildIdAsync(guildId);
        if (tenant is null)
        {
            await command.FollowupAsync("Server not configured.", ephemeral: true);
            return;
        }

        var result = await translationRouter.TranslateAsync(tenant.Id, text, language.ToLowerInvariant());

        if (!result.Success)
        {
            await command.FollowupAsync($"Translation failed: {result.ErrorMessage}", ephemeral: true);
            return;
        }

        var embed = new EmbedBuilder()
            .WithTitle($"Translation to {language.ToUpperInvariant()}")
            .WithColor(Constants.NebulaPurple)
            .WithDescription(result.TranslatedText)
            .AddField("Source", result.DetectedSourceLanguage, true)
            .AddField("Provider", result.ProviderUsed.ToString(), true)
            .AddField("Characters", result.CharacterCount.ToString(), true)
            .WithFooter($"Latency: {result.LatencyMs}ms")
            .WithTimestamp(DateTimeOffset.UtcNow)
            .Build();

        await command.FollowupAsync(embed: embed);
    }

    private async Task HandleTranslateThreadAsync(SocketSlashCommand command)
    {
        if (command.GuildId is not { } guildId)
        {
            await command.RespondAsync("This command can only be used in a server.", ephemeral: true);
            return;
        }

        var countObj = command.Data.Options.FirstOrDefault(o => o.Name == "count")?.Value;
        var language = command.Data.Options.FirstOrDefault(o => o.Name == "language")?.Value as string;
        var count = countObj is long l ? (int)l : 5;

        if (count < 1) count = 1;
        if (count > 10) count = 10;

        if (string.IsNullOrWhiteSpace(language))
        {
            await command.RespondAsync("Language is required.", ephemeral: true);
            return;
        }

        await command.DeferAsync();

        var channel = command.Channel;
        var messages = await channel.GetMessagesAsync(count).FlattenAsync();

        using var scope = _serviceProvider.CreateScope();
        var tenantResolver = scope.ServiceProvider.GetRequiredService<ITenantResolver>();
        var translationRouter = scope.ServiceProvider.GetRequiredService<ITranslationRouter>();

        var tenant = await tenantResolver.ResolveByGuildIdAsync(guildId);
        if (tenant is null)
        {
            await command.FollowupAsync("Server not configured.", ephemeral: true);
            return;
        }

        var embedBuilder = new EmbedBuilder()
            .WithTitle($"Thread Translation to {language!.ToUpperInvariant()}")
            .WithColor(Constants.NebulaPurple)
            .WithTimestamp(DateTimeOffset.UtcNow);

        foreach (var msg in messages.Where(m => !m.Author.IsBot && !string.IsNullOrWhiteSpace(m.Content)))
        {
            var result = await translationRouter.TranslateAsync(tenant.Id, msg.Content, language.ToLowerInvariant());
            var value = result.Success ? result.TranslatedText : $"Error: {result.ErrorMessage}";
            if (value.Length > 1024) value = value[..1021] + "...";
            embedBuilder.AddField($"{msg.Author.Username}", value);
        }

        await command.FollowupAsync(embed: embedBuilder.Build());
    }

    private async Task HandleLanguageAsync(SocketSlashCommand command)
    {
        if (command.GuildId is not { } guildId)
        {
            await command.RespondAsync("This command can only be used in a server.", ephemeral: true);
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

        var settings = await db.GuildSettings
            .FirstOrDefaultAsync(gs => gs.DiscordGuildId == guildId);

        if (settings is null)
        {
            await command.RespondAsync("No settings found for this server.", ephemeral: true);
            return;
        }

        var codeOption = command.Data.Options.FirstOrDefault(o => o.Name == "code");
        if (codeOption?.Value is not string newCode || string.IsNullOrWhiteSpace(newCode))
        {
            var embed = new EmbedBuilder()
                .WithTitle("◉ Default Language")
                .WithColor(Constants.NebulaPurple)
                .WithDescription($"Current default language: **{settings.DefaultLanguageCode}**\n\nUse `/orbita-language code:es` to change it.")
                .Build();

            await command.RespondAsync(embed: embed, ephemeral: true);
            return;
        }

        settings.DefaultLanguageCode = newCode.ToLowerInvariant().Trim();
        settings.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var confirmEmbed = new EmbedBuilder()
            .WithTitle("◉ Language Updated")
            .WithColor(Constants.NebulaPurple)
            .WithDescription($"Default language set to **{settings.DefaultLanguageCode}**.")
            .Build();

        await command.RespondAsync(embed: confirmEmbed, ephemeral: true);
    }

    private async Task HandleLiveStatsAsync(SocketSlashCommand command)
    {
        if (command.GuildId is not { } guildId)
        {
            await command.RespondAsync("This command can only be used in a server.", ephemeral: true);
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

        var today = DateTime.UtcNow.Date;
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.DiscordGuildId == guildId);
        if (tenant is null)
        {
            await command.RespondAsync("Server not configured.", ephemeral: true);
            return;
        }

        var translationsToday = await db.TranslationLogs
            .CountAsync(t => t.TenantId == tenant.Id && t.CreatedAt >= today && t.Success);

        var topLanguages = await db.TranslationLogs
            .Where(t => t.TenantId == tenant.Id && t.CreatedAt >= today && t.Success)
            .GroupBy(t => t.TargetLanguage)
            .Select(g => new { Language = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync();

        var topLangDisplay = topLanguages.Count > 0
            ? string.Join("\n", topLanguages.Select(l => $"**{l.Language.ToUpperInvariant()}**: {l.Count}"))
            : "No translations yet today.";

        var embedBuilder = new EmbedBuilder()
            .WithTitle("◉ Orbita — Live Statistics")
            .WithColor(Constants.NebulaPurple)
            .AddField("Translations Today", translationsToday.ToString(), true)
            .AddField("Top Languages Today", topLangDisplay, false)
            .WithFooter("Orbita — Translation for Discord")
            .WithTimestamp(DateTimeOffset.UtcNow);

        await command.RespondAsync(embed: embedBuilder.Build(), ephemeral: true);
    }
}
