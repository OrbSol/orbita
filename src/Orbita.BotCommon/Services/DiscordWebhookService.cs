using System.Collections.Concurrent;
using Discord;
using Discord.WebSocket;
using Discord.Webhook;
using Microsoft.Extensions.Logging;
using Orbita.Core.Interfaces;

namespace Orbita.BotCommon.Services;

public class DiscordWebhookService : IWebhookService
{
    private readonly DiscordSocketClient _client;
    private readonly ILogger<DiscordWebhookService> _logger;
    private readonly ConcurrentDictionary<ulong, ulong> _webhookCache = new();

    private const string WebhookName = "Orbita Translate";

    public DiscordWebhookService(DiscordSocketClient client, ILogger<DiscordWebhookService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task SendAsUserAsync(ulong channelId, string username, string avatarUrl, string content)
    {
        var webhookId = await GetOrCreateWebhookAsync(channelId);
        using var webhookClient = new DiscordWebhookClient(webhookId, (await GetWebhookTokenAsync(channelId, webhookId)));

        await webhookClient.SendMessageAsync(
            text: content,
            username: username,
            avatarUrl: avatarUrl);
    }

    private async Task<ulong> GetOrCreateWebhookAsync(ulong channelId)
    {
        if (_webhookCache.TryGetValue(channelId, out var cachedId))
            return cachedId;

        var channel = _client.GetChannel(channelId) as ITextChannel;
        if (channel is null)
            throw new InvalidOperationException($"Channel {channelId} not found or is not a text channel.");

        var webhooks = await channel.GetWebhooksAsync();
        var existing = webhooks.FirstOrDefault(w => w.Name == WebhookName && w.Creator?.Id == _client.CurrentUser.Id);

        if (existing is not null)
        {
            _webhookCache[channelId] = existing.Id;
            return existing.Id;
        }

        var webhook = await channel.CreateWebhookAsync(WebhookName);
        _webhookCache[channelId] = webhook.Id;
        _logger.LogInformation("Created webhook '{Name}' in channel {ChannelId}.", WebhookName, channelId);
        return webhook.Id;
    }

    private async Task<string> GetWebhookTokenAsync(ulong channelId, ulong webhookId)
    {
        var channel = _client.GetChannel(channelId) as ITextChannel;
        if (channel is null)
            throw new InvalidOperationException($"Channel {channelId} not found.");

        var webhooks = await channel.GetWebhooksAsync();
        var webhook = webhooks.FirstOrDefault(w => w.Id == webhookId);

        return webhook?.Token ?? throw new InvalidOperationException($"Webhook {webhookId} token not found.");
    }
}
