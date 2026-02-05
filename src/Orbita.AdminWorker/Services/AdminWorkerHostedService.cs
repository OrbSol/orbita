using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Orbita.BotCommon.Configuration;
using Orbita.BotCommon.Handlers;
using Orbita.AdminWorker.Handlers;

namespace Orbita.AdminWorker.Services;

public class AdminWorkerHostedService : IHostedService
{
    private readonly DiscordSocketClient _client;
    private readonly BotWorkerOptions _options;
    private readonly GuildEventHandler _guildHandler;
    private readonly AuditEventHandler _auditEventHandler;
    private readonly AdminSlashCommandHandler _slashCommandHandler;
    private readonly ILogger<AdminWorkerHostedService> _logger;

    public AdminWorkerHostedService(
        DiscordSocketClient client,
        IOptions<BotWorkerOptions> options,
        GuildEventHandler guildHandler,
        AuditEventHandler auditEventHandler,
        AdminSlashCommandHandler slashCommandHandler,
        ILogger<AdminWorkerHostedService> logger)
    {
        _client = client;
        _options = options.Value;
        _guildHandler = guildHandler;
        _auditEventHandler = auditEventHandler;
        _slashCommandHandler = slashCommandHandler;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _client.Log += OnLogAsync;
        _client.Ready += OnReadyAsync;
        _client.GuildAvailable += _guildHandler.HandleGuildAvailableAsync;
        _client.JoinedGuild += _guildHandler.HandleJoinedGuildAsync;
        _client.LeftGuild += _guildHandler.HandleLeftGuildAsync;
        _client.MessageUpdated += _auditEventHandler.HandleMessageUpdatedAsync;
        _client.MessageDeleted += _auditEventHandler.HandleMessageDeletedAsync;
        _client.GuildMemberUpdated += _auditEventHandler.HandleGuildMemberUpdatedAsync;
        _client.UserJoined += HandleUserJoinedAsync;
        _client.UserLeft += HandleUserLeftAsync;
        _client.SlashCommandExecuted += _slashCommandHandler.HandleSlashCommandAsync;

        if (string.IsNullOrWhiteSpace(_options.BotToken))
        {
            _logger.LogWarning("Discord bot token is not configured. AdminWorker will not start.");
            return;
        }

        await _client.LoginAsync(TokenType.Bot, _options.BotToken);
        await _client.StartAsync();

        _logger.LogInformation("AdminWorker is starting...");
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _client.SlashCommandExecuted -= _slashCommandHandler.HandleSlashCommandAsync;
        _client.UserLeft -= HandleUserLeftAsync;
        _client.UserJoined -= HandleUserJoinedAsync;
        _client.GuildMemberUpdated -= _auditEventHandler.HandleGuildMemberUpdatedAsync;
        _client.MessageDeleted -= _auditEventHandler.HandleMessageDeletedAsync;
        _client.MessageUpdated -= _auditEventHandler.HandleMessageUpdatedAsync;
        _client.LeftGuild -= _guildHandler.HandleLeftGuildAsync;
        _client.JoinedGuild -= _guildHandler.HandleJoinedGuildAsync;
        _client.GuildAvailable -= _guildHandler.HandleGuildAvailableAsync;
        _client.Ready -= OnReadyAsync;
        _client.Log -= OnLogAsync;

        await _client.StopAsync();
        _logger.LogInformation("AdminWorker has stopped.");
    }

    private async Task OnReadyAsync()
    {
        _logger.LogInformation("AdminWorker connected as {Username}#{Discriminator} ({Id}).",
            _client.CurrentUser.Username, _client.CurrentUser.Discriminator, _client.CurrentUser.Id);
        _logger.LogInformation("Connected to {GuildCount} guild(s).", _client.Guilds.Count);

        // AdminWorker is responsible for registering ALL slash commands for all workers
        await _slashCommandHandler.RegisterAllCommandsAsync(_client, _logger);
    }

    private async Task HandleUserJoinedAsync(SocketGuildUser user)
    {
        // Audit logging only
        await _auditEventHandler.HandleUserJoinedAuditAsync(user);
    }

    private async Task HandleUserLeftAsync(SocketGuild guild, SocketUser user)
    {
        // Audit logging only
        await _auditEventHandler.HandleUserLeftAuditAsync(guild, user);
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
