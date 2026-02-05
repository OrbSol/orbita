using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Orbita.BotCommon.Configuration;
using Orbita.BotCommon.Handlers;
using Orbita.CommunityWorker.Handlers;

namespace Orbita.CommunityWorker.Services;

public class CommunityWorkerHostedService : IHostedService
{
    private readonly DiscordSocketClient _client;
    private readonly BotWorkerOptions _options;
    private readonly AutoModHandler _autoModHandler;
    private readonly CustomCommandHandler _customCommandHandler;
    private readonly LevelingHandler _levelingHandler;
    private readonly WelcomeLeaveHandler _welcomeLeaveHandler;
    private readonly StarboardHandler _starboardHandler;
    private readonly ReactionRoleHandler _reactionRoleHandler;
    private readonly CommunitySlashCommandHandler _slashCommandHandler;
    private readonly ILogger<CommunityWorkerHostedService> _logger;

    public CommunityWorkerHostedService(
        DiscordSocketClient client,
        IOptions<BotWorkerOptions> options,
        AutoModHandler autoModHandler,
        CustomCommandHandler customCommandHandler,
        LevelingHandler levelingHandler,
        WelcomeLeaveHandler welcomeLeaveHandler,
        StarboardHandler starboardHandler,
        ReactionRoleHandler reactionRoleHandler,
        CommunitySlashCommandHandler slashCommandHandler,
        ILogger<CommunityWorkerHostedService> logger)
    {
        _client = client;
        _options = options.Value;
        _autoModHandler = autoModHandler;
        _customCommandHandler = customCommandHandler;
        _levelingHandler = levelingHandler;
        _welcomeLeaveHandler = welcomeLeaveHandler;
        _starboardHandler = starboardHandler;
        _reactionRoleHandler = reactionRoleHandler;
        _slashCommandHandler = slashCommandHandler;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _client.Log += OnLogAsync;
        _client.Ready += OnReadyAsync;
        _client.ReactionAdded += HandleReactionAddedPipelineAsync;
        _client.ReactionRemoved += _reactionRoleHandler.HandleReactionRemovedAsync;
        _client.MessageReceived += HandleMessageReceivedPipelineAsync;
        _client.UserJoined += HandleUserJoinedAsync;
        _client.UserLeft += HandleUserLeftAsync;
        _client.SlashCommandExecuted += _slashCommandHandler.HandleSlashCommandAsync;

        if (string.IsNullOrWhiteSpace(_options.BotToken))
        {
            _logger.LogWarning("Discord bot token is not configured. CommunityWorker will not start.");
            return;
        }

        await _client.LoginAsync(TokenType.Bot, _options.BotToken);
        await _client.StartAsync();

        _logger.LogInformation("CommunityWorker is starting...");
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _client.SlashCommandExecuted -= _slashCommandHandler.HandleSlashCommandAsync;
        _client.UserLeft -= HandleUserLeftAsync;
        _client.UserJoined -= HandleUserJoinedAsync;
        _client.MessageReceived -= HandleMessageReceivedPipelineAsync;
        _client.ReactionRemoved -= _reactionRoleHandler.HandleReactionRemovedAsync;
        _client.ReactionAdded -= HandleReactionAddedPipelineAsync;
        _client.Ready -= OnReadyAsync;
        _client.Log -= OnLogAsync;

        await _client.StopAsync();
        _logger.LogInformation("CommunityWorker has stopped.");
    }

    private Task OnReadyAsync()
    {
        _logger.LogInformation("CommunityWorker connected as {Username}#{Discriminator} ({Id}).",
            _client.CurrentUser.Username, _client.CurrentUser.Discriminator, _client.CurrentUser.Id);
        _logger.LogInformation("Connected to {GuildCount} guild(s).", _client.Guilds.Count);

        // CommunityWorker does NOT register slash commands — AdminWorker handles that
        return Task.CompletedTask;
    }

    private async Task HandleMessageReceivedPipelineAsync(SocketMessage message)
    {
        // 1. Auto-mod (may delete message, stops pipeline)
        if (await _autoModHandler.HandleMessageForAutoModAsync(message))
            return;

        // 2. Custom commands (stops pipeline if matched)
        if (await _customCommandHandler.HandleMessageForCommandAsync(message))
            return;

        // 3. XP grant (fire-and-forget)
        _ = _levelingHandler.HandleMessageForXpAsync(message);
    }

    private async Task HandleReactionAddedPipelineAsync(
        Cacheable<IUserMessage, ulong> cachedMessage,
        Cacheable<IMessageChannel, ulong> cachedChannel,
        SocketReaction reaction)
    {
        // Reaction roles first (blocking)
        var handled = await _reactionRoleHandler.HandleReactionAddedAsync(cachedMessage, cachedChannel, reaction);
        if (handled)
            return;

        // Starboard check (fire-and-forget)
        _ = _starboardHandler.HandleReactionForStarboardAsync(cachedMessage, cachedChannel, reaction);
    }

    private async Task HandleUserJoinedAsync(SocketGuildUser user)
    {
        await _welcomeLeaveHandler.HandleUserJoinedAsync(user);
    }

    private async Task HandleUserLeftAsync(SocketGuild guild, SocketUser user)
    {
        await _welcomeLeaveHandler.HandleUserLeftAsync(guild, user);
    }

    private Task OnLogAsync(LogMessage msg)
    {
        var logLevel = msg.Severity switch
        {
            LogSeverity.Critical => LogLevel.Critical,
            LogSeverity.Error => LogLevel.Error,
            LogSeverity.Warning => LogLevel.Warning,
            LogSeverity.Info => LogLevel.Information,
            LogSeverity.Verbose => LogLevel.Debug,
            LogSeverity.Debug => LogLevel.Trace,
            _ => LogLevel.Information
        };

        _logger.Log(logLevel, msg.Exception, "[Discord] {Source}: {Message}", msg.Source, msg.Message);
        return Task.CompletedTask;
    }
}
