using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orbita.Core.Enums;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;

namespace Orbita.BotCommon.Handlers;

public class AdminSlashCommandHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AdminSlashCommandHandler> _logger;

    public AdminSlashCommandHandler(
        IServiceProvider serviceProvider,
        ILogger<AdminSlashCommandHandler> logger)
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
                case "orbita-setup":
                    await HandleSetupAsync(command);
                    break;
                case "orbita-help":
                    await HandleHelpAsync(command);
                    break;
                case "orbita-stats":
                    await HandleStatsAsync(command);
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
                    source: "AdminSlashCommandHandler",
                    message: ex.Message,
                    stackTrace: ex.StackTrace,
                    context: $"Command={command.Data.Name}, GuildId={command.GuildId}");
            }
            catch { }
            await command.RespondAsync("An error occurred processing your command.", ephemeral: true);
        }
    }

    /// <summary>
    /// Registers ALL slash commands for ALL workers on a per-guild basis.
    /// Only the AdminWorker should call this method.
    /// </summary>
    public async Task RegisterAllCommandsAsync(DiscordSocketClient client, ILogger logger)
    {
        var commands = BuildAllCommandDefinitions();

        foreach (var guild in client.Guilds)
        {
            try
            {
                await guild.BulkOverwriteApplicationCommandAsync(commands);
                logger.LogDebug("Registered slash commands for guild {GuildName} ({GuildId})", guild.Name, guild.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to register slash commands for guild {GuildId}", guild.Id);
            }
        }

        logger.LogInformation("Slash command registration complete.");
    }

    public static ApplicationCommandProperties[] BuildAllCommandDefinitions()
    {
        return
        [
            // Admin commands
            new SlashCommandBuilder()
                .WithName("orbita-setup")
                .WithDescription("View server configuration for Orbita")
                .Build(),
            new SlashCommandBuilder()
                .WithName("orbita-help")
                .WithDescription("Show Orbita usage guide and available commands")
                .Build(),
            new SlashCommandBuilder()
                .WithName("orbita-stats")
                .WithDescription("View your plan usage and credit balances")
                .Build(),

            // Translation commands
            new SlashCommandBuilder()
                .WithName("orbita-language")
                .WithDescription("Get or set the default translation language")
                .AddOption("code", ApplicationCommandOptionType.String, "Language code (e.g. es, fr, de)", isRequired: false)
                .Build(),
            new SlashCommandBuilder()
                .WithName("orbita-translate")
                .WithDescription("Translate text to a specified language")
                .AddOption("text", ApplicationCommandOptionType.String, "Text to translate", isRequired: true)
                .AddOption("language", ApplicationCommandOptionType.String, "Target language code (e.g. es, fr, de)", isRequired: true)
                .Build(),
            new SlashCommandBuilder()
                .WithName("orbita-translate-thread")
                .WithDescription("Translate the last N messages in this channel")
                .AddOption("count", ApplicationCommandOptionType.Integer, "Number of messages to translate (1-10)", isRequired: true)
                .AddOption("language", ApplicationCommandOptionType.String, "Target language code", isRequired: true)
                .Build(),
            new SlashCommandBuilder()
                .WithName("orbita-live-stats")
                .WithDescription("View live translation statistics for this server")
                .Build(),

            // Community commands
            new SlashCommandBuilder()
                .WithName("orbita-roles")
                .WithDescription("Post a flag emoji reaction role message for language roles")
                .Build(),
            new SlashCommandBuilder()
                .WithName("orbita-rank")
                .WithDescription("View your XP, level, and progress to the next level")
                .AddOption("user", ApplicationCommandOptionType.User, "User to check (defaults to yourself)", isRequired: false)
                .Build(),
            new SlashCommandBuilder()
                .WithName("orbita-leaderboard")
                .WithDescription("View the top 10 users by XP in this server")
                .Build(),
        ];
    }

    private async Task HandleSetupAsync(SocketSlashCommand command)
    {
        if (command.GuildId is not { } guildId)
        {
            await command.RespondAsync("This command can only be used in a server.", ephemeral: true);
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

        var tenant = await db.Tenants
            .Include(t => t.GuildSettings)
            .Include(t => t.Subscriptions)
                .ThenInclude(s => s.Plan)
            .FirstOrDefaultAsync(t => t.DiscordGuildId == guildId);

        if (tenant?.GuildSettings is null)
        {
            await command.RespondAsync("This server has not been configured yet. The bot will auto-provision on the next restart.", ephemeral: true);
            return;
        }

        var gs = tenant.GuildSettings;
        var translationSub = tenant.Subscriptions
            .FirstOrDefault(s => s.Plan?.Category == PlanCategory.Translation && s.Status == Core.Enums.SubscriptionStatus.Active);
        var planName = translationSub?.Plan?.Name ?? "Free";

        var embed = new EmbedBuilder()
            .WithTitle("◉ Orbita Server Configuration")
            .WithColor(Constants.NebulaPurple)
            .AddField("Translation", gs.TranslationEnabled ? "✅ Enabled" : "❌ Disabled", true)
            .AddField("Default Language", gs.DefaultLanguageCode, true)
            .AddField("Preferred Provider", gs.PreferredProvider.ToString(), true)
            .AddField("Current Plan", planName, true)
            .AddField("Log Channel", gs.LogChannelId.HasValue ? $"<#{gs.LogChannelId}>" : "Not set", true)
            .WithFooter("Use /orbita-help for available commands")
            .WithTimestamp(DateTimeOffset.UtcNow)
            .Build();

        await command.RespondAsync(embed: embed, ephemeral: true);
    }

    private async Task HandleHelpAsync(SocketSlashCommand command)
    {
        var embed = new EmbedBuilder()
            .WithTitle("◉ Orbita — How to Use")
            .WithColor(Constants.NebulaPurple)
            .WithDescription("Orbita translates messages automatically when you react with a country flag emoji.")
            .AddField("🏁 Flag Reactions",
                "React to any message with a country flag (e.g. 🇫🇷 🇩🇪 🇯🇵) and Orbita will post a translation in that language.")
            .AddField("📋 Available Commands",
                "`/orbita-setup` — View server configuration\n" +
                "`/orbita-help` — Show this help message\n" +
                "`/orbita-stats` — View plan usage and credits\n" +
                "`/orbita-language [code]` — Get or set the default language")
            .AddField("💡 Examples",
                "React with 🇪🇸 to translate to Spanish\n" +
                "React with 🇯🇵 to translate to Japanese\n" +
                "`/orbita-language es` to set default language to Spanish")
            .WithFooter("Orbita — Translation for Discord")
            .WithTimestamp(DateTimeOffset.UtcNow)
            .Build();

        await command.RespondAsync(embed: embed, ephemeral: true);
    }

    private async Task HandleStatsAsync(SocketSlashCommand command)
    {
        if (command.GuildId is not { } guildId)
        {
            await command.RespondAsync("This command can only be used in a server.", ephemeral: true);
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

        var tenant = await db.Tenants
            .Include(t => t.PlanState)
                .ThenInclude(ps => ps!.Plan)
            .Include(t => t.CreditBalance)
            .FirstOrDefaultAsync(t => t.DiscordGuildId == guildId);

        if (tenant?.PlanState is null)
        {
            await command.RespondAsync("No plan data found for this server.", ephemeral: true);
            return;
        }

        var ps = tenant.PlanState;
        var cb = tenant.CreditBalance;
        var planName = ps.Plan?.Name ?? "Free";

        var embedBuilder = new EmbedBuilder()
            .WithTitle("◉ Orbita — Usage Statistics")
            .WithColor(Constants.NebulaPurple)
            .AddField("Plan", planName, true)
            .AddField("Characters Used", ps.CharactersUsedThisMonth.ToString("N0"), true)
            .AddField("Characters Remaining", ps.CharactersRemainingThisMonth.ToString("N0"), true)
            .AddField("Resets On", ps.MonthResetDate.ToString("MMM d, yyyy"), true);

        if (cb is not null)
        {
            var totalCredits = cb.RemainingCredits + cb.AzureCredits + cb.GoogleCredits + cb.DeepLCredits;
            embedBuilder
                .AddField("Total Credits", totalCredits.ToString("N0"), true)
                .AddField("Credit Breakdown",
                    $"Azure: {cb.AzureCredits:N0}\n" +
                    $"Google: {cb.GoogleCredits:N0}\n" +
                    $"DeepL: {cb.DeepLCredits:N0}\n" +
                    $"General: {cb.RemainingCredits:N0}", false);
        }

        embedBuilder
            .WithFooter("Orbita — Translation for Discord")
            .WithTimestamp(DateTimeOffset.UtcNow);

        await command.RespondAsync(embed: embedBuilder.Build(), ephemeral: true);
    }
}
