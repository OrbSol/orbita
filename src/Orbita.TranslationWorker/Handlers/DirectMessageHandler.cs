using System.Collections.Concurrent;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orbita.BotCommon;
using Orbita.Core.Interfaces;

namespace Orbita.TranslationWorker.Handlers;

public class DirectMessageHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DirectMessageHandler> _logger;
    private readonly ConcurrentDictionary<ulong, SlidingWindowCounter> _userRateLimits = new();

    private const int MaxPerHour = 10;

    public DirectMessageHandler(IServiceProvider serviceProvider, ILogger<DirectMessageHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task HandleMessageReceivedAsync(SocketMessage message)
    {
        if (message.Author.IsBot)
            return;

        if (message.Channel is not IDMChannel dmChannel)
            return;

        if (string.IsNullOrWhiteSpace(message.Content))
            return;

        // Rate limit: 10 DM translations per hour per user
        var counter = _userRateLimits.GetOrAdd(message.Author.Id, _ => new SlidingWindowCounter());
        if (!counter.TryAcquire(MaxPerHour, TimeSpan.FromHours(1)))
        {
            await dmChannel.SendMessageAsync("You've reached the DM translation limit (10/hour). Please try again later.");
            return;
        }

        // Parse: expected format "translate <lang> <text>" or just text (defaults to en)
        var content = message.Content.Trim();
        string targetLanguage = "en";
        string textToTranslate = content;

        if (content.StartsWith("translate ", StringComparison.OrdinalIgnoreCase))
        {
            var parts = content[10..].TrimStart().Split(' ', 2);
            if (parts.Length == 2 && parts[0].Length >= 2 && parts[0].Length <= 5)
            {
                targetLanguage = parts[0].ToLowerInvariant();
                textToTranslate = parts[1];
            }
        }

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var translationRouter = scope.ServiceProvider.GetRequiredService<ITranslationRouter>();

            // Use tenant 1 for DM translations (debug/default tenant)
            var result = await translationRouter.TranslateAsync(1, textToTranslate, targetLanguage);

            if (!result.Success)
            {
                await dmChannel.SendMessageAsync($"Translation failed: {result.ErrorMessage}");
                return;
            }

            var embed = new EmbedBuilder()
                .WithTitle($"Translation to {targetLanguage.ToUpperInvariant()}")
                .WithColor(Constants.NebulaPurple)
                .WithDescription(result.TranslatedText)
                .AddField("Detected Language", result.DetectedSourceLanguage, true)
                .AddField("Provider", result.ProviderUsed.ToString(), true)
                .AddField("Characters", result.CharacterCount.ToString(), true)
                .WithFooter($"Latency: {result.LatencyMs}ms | Usage: translate <lang> <text>")
                .WithTimestamp(DateTimeOffset.UtcNow)
                .Build();

            await dmChannel.SendMessageAsync(embed: embed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling DM translation for user {UserId}.", message.Author.Id);
            await dmChannel.SendMessageAsync("An error occurred processing your translation.");
        }
    }

    private class SlidingWindowCounter
    {
        private readonly object _lock = new();
        private readonly Queue<DateTime> _timestamps = new();

        public bool TryAcquire(int maxCount, TimeSpan window)
        {
            lock (_lock)
            {
                var now = DateTime.UtcNow;
                var cutoff = now - window;
                while (_timestamps.Count > 0 && _timestamps.Peek() < cutoff)
                    _timestamps.Dequeue();
                if (_timestamps.Count >= maxCount)
                    return false;
                _timestamps.Enqueue(now);
                return true;
            }
        }
    }
}
