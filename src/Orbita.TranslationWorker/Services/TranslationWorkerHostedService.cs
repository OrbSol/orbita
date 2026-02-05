using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Orbita.BotCommon.Configuration;
using Orbita.BotCommon.Handlers;
using Orbita.TranslationWorker.Handlers;

namespace Orbita.TranslationWorker.Services;

public class TranslationWorkerHostedService : IHostedService
{
    private readonly DiscordSocketClient _client;
    private readonly BotWorkerOptions _options;
    private readonly ReactionAddedHandler _reactionHandler;
    private readonly DirectMessageHandler _directMessageHandler;
    private readonly TranslationSlashCommandHandler _slashCommandHandler;
    private readonly ILogger<TranslationWorkerHostedService> _logger;

    public TranslationWorkerHostedService(
        DiscordSocketClient client,
        IOptions<BotWorkerOptions> options,
        ReactionAddedHandler reactionHandler,
        DirectMessageHandler directMessageHandler,
        TranslationSlashCommandHandler slashCommandHandler,
        ILogger<TranslationWorkerHostedService> logger)
    {
        _client = client;
        _options = options.Value;
        _reactionHandler = reactionHandler;
        _directMessageHandler = directMessageHandler;
        _slashCommandHandler = slashCommandHandler;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _client.Log += OnLogAsync;
        _client.Ready += OnReadyAsync;
        _client.ReactionAdded += HandleReactionAddedAsync;
        _client.MessageReceived += _directMessageHandler.HandleMessageReceivedAsync;
        _client.SlashCommandExecuted += _slashCommandHandler.HandleSlashCommandAsync;

        if (string.IsNullOrWhiteSpace(_options.BotToken))
        {
            _logger.LogWarning("Discord bot token is not configured. TranslationWorker will not start.");
            return;
        }

        await _client.LoginAsync(TokenType.Bot, _options.BotToken);
        await _client.StartAsync();

        _logger.LogInformation("TranslationWorker is starting...");
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _client.SlashCommandExecuted -= _slashCommandHandler.HandleSlashCommandAsync;
        _client.MessageReceived -= _directMessageHandler.HandleMessageReceivedAsync;
        _client.ReactionAdded -= HandleReactionAddedAsync;
        _client.Ready -= OnReadyAsync;
        _client.Log -= OnLogAsync;

        await _client.StopAsync();
        _logger.LogInformation("TranslationWorker has stopped.");
    }

    private Task OnReadyAsync()
    {
        _logger.LogInformation("TranslationWorker connected as {Username}#{Discriminator} ({Id}).",
            _client.CurrentUser.Username, _client.CurrentUser.Discriminator, _client.CurrentUser.Id);
        _logger.LogInformation("Connected to {GuildCount} guild(s).", _client.Guilds.Count);

        // TranslationWorker does NOT register slash commands — AdminWorker handles that
        return Task.CompletedTask;
    }

    private async Task HandleReactionAddedAsync(
        Cacheable<IUserMessage, ulong> cachedMessage,
        Cacheable<IMessageChannel, ulong> cachedChannel,
        SocketReaction reaction)
    {
        await _reactionHandler.HandleReactionAddedAsync(cachedMessage, cachedChannel, reaction);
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
