using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using Orbita.Core.Interfaces;

namespace Orbita.BotCommon.Services;

public class LogChannelService : ILogChannelService
{
    private readonly DiscordSocketClient _client;
    private readonly ILogger<LogChannelService> _logger;

    public LogChannelService(DiscordSocketClient client, ILogger<LogChannelService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task SendTranslationLogAsync(
        ulong logChannelId, ulong guildId, ulong channelId,
        string sourceLanguage, string targetLanguage, int characterCount, string provider)
    {
        try
        {
            if (_client.GetChannel(logChannelId) is not ITextChannel channel)
                return;

            var embed = new EmbedBuilder()
                .WithTitle("Translation Completed")
                .WithColor(Constants.SuccessGreen)
                .AddField("Channel", $"<#{channelId}>", true)
                .AddField("Direction", $"{sourceLanguage} -> {targetLanguage}", true)
                .AddField("Characters", characterCount.ToString("N0"), true)
                .AddField("Provider", provider, true)
                .WithTimestamp(DateTimeOffset.UtcNow)
                .Build();

            await channel.SendMessageAsync(embed: embed);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send translation log to channel {ChannelId}.", logChannelId);
        }
    }

    public async Task SendErrorLogAsync(ulong logChannelId, ulong guildId, string error)
    {
        try
        {
            if (_client.GetChannel(logChannelId) is not ITextChannel channel)
                return;

            var embed = new EmbedBuilder()
                .WithTitle("Translation Error")
                .WithColor(Constants.ErrorRed)
                .WithDescription(error.Length > 1024 ? error[..1024] : error)
                .WithTimestamp(DateTimeOffset.UtcNow)
                .Build();

            await channel.SendMessageAsync(embed: embed);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send error log to channel {ChannelId}.", logChannelId);
        }
    }

    public async Task SendCommunityLogAsync(ulong logChannelId, ulong guildId, string title, string description, uint color)
    {
        try
        {
            if (_client.GetChannel(logChannelId) is not ITextChannel channel)
                return;

            var embed = new EmbedBuilder()
                .WithTitle(title)
                .WithColor(color)
                .WithDescription(description.Length > 1024 ? description[..1024] : description)
                .WithTimestamp(DateTimeOffset.UtcNow)
                .Build();

            await channel.SendMessageAsync(embed: embed);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send community log to channel {ChannelId}.", logChannelId);
        }
    }

    public async Task SendAutoModLogAsync(ulong logChannelId, ulong guildId, string title, string description)
    {
        try
        {
            if (_client.GetChannel(logChannelId) is not ITextChannel channel)
                return;

            var embed = new EmbedBuilder()
                .WithTitle(title)
                .WithColor(Constants.AutoModOrange)
                .WithDescription(description.Length > 1024 ? description[..1024] : description)
                .WithTimestamp(DateTimeOffset.UtcNow)
                .Build();

            await channel.SendMessageAsync(embed: embed);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send auto-mod log to channel {ChannelId}.", logChannelId);
        }
    }

    public async Task SendLevelUpLogAsync(ulong logChannelId, ulong guildId, string title, string description)
    {
        try
        {
            if (_client.GetChannel(logChannelId) is not ITextChannel channel)
                return;

            var embed = new EmbedBuilder()
                .WithTitle(title)
                .WithColor(Constants.LevelUpGold)
                .WithDescription(description.Length > 1024 ? description[..1024] : description)
                .WithTimestamp(DateTimeOffset.UtcNow)
                .Build();

            await channel.SendMessageAsync(embed: embed);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send level-up log to channel {ChannelId}.", logChannelId);
        }
    }
}
