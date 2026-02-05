using System.Collections.Concurrent;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orbita.Core.Discord;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Extensions;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;

namespace Orbita.TranslationWorker.Handlers;

public class ReactionAddedHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IWebhookService _webhookService;
    private readonly ILogger<ReactionAddedHandler> _logger;

    // Multi-target dedup: (messageId, language) -> last translated time
    private static readonly ConcurrentDictionary<(ulong MessageId, string Language), DateTime> _dedupCache = new();
    private static readonly TimeSpan DedupWindow = TimeSpan.FromMinutes(5);

    public ReactionAddedHandler(
        IServiceProvider serviceProvider,
        IWebhookService webhookService,
        ILogger<ReactionAddedHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _webhookService = webhookService;
        _logger = logger;
    }

    public async Task HandleReactionAddedAsync(
        Cacheable<IUserMessage, ulong> cachedMessage,
        Cacheable<IMessageChannel, ulong> cachedChannel,
        SocketReaction reaction)
    {
        try
        {
            // 1. Check emoji against FlagLanguageMap (fast reject, no DB)
            var emojiName = reaction.Emote.Name;
            if (!FlagLanguageMap.TryGetLanguage(emojiName, out var targetLanguage))
                return;

            // 2. Ignore bot reactions
            if (reaction.User.IsSpecified && reaction.User.Value.IsBot)
                return;

            // 3. Multi-target dedup: skip if same message+language translated in last 5 min
            var dedupKey = (cachedMessage.Id, targetLanguage);
            var now = DateTime.UtcNow;
            if (_dedupCache.TryGetValue(dedupKey, out var lastTranslated) && now - lastTranslated < DedupWindow)
            {
                _logger.LogDebug("Dedup: skipping {MessageId}+{Lang}, last translated {Ago}s ago.",
                    cachedMessage.Id, targetLanguage, (now - lastTranslated).TotalSeconds);
                return;
            }

            // 4. Create DI scope
            using var scope = _serviceProvider.CreateScope();
            var tenantResolver = scope.ServiceProvider.GetRequiredService<ITenantResolver>();
            var translationRouter = scope.ServiceProvider.GetRequiredService<ITranslationRouter>();
            var rateLimiter = scope.ServiceProvider.GetRequiredService<ITranslationRateLimiter>();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            // 5. Download message + channel
            var channel = await cachedChannel.GetOrDownloadAsync();
            if (channel is not ITextChannel textChannel)
                return;

            var message = await cachedMessage.GetOrDownloadAsync();
            if (message is null)
                return;

            // 6. Skip bot authors
            if (message.Author.IsBot)
                return;

            // Skip empty messages
            if (string.IsNullOrWhiteSpace(message.Content))
                return;

            // 7. Resolve tenant by guild ID
            var guildId = textChannel.GuildId;
            var tenant = await tenantResolver.ResolveByGuildIdAsync(guildId);
            if (tenant is null)
                return;

            // 8. Validate: tenant active, translation enabled, channel not excluded
            if (!tenant.IsActive)
                return;

            if (tenant.GuildSettings is null || !tenant.GuildSettings.TranslationEnabled)
                return;

            var channelSettings = tenant.GuildSettings.ChannelSettings
                .FirstOrDefault(cs => cs.DiscordChannelId == textChannel.Id);
            if (channelSettings is not null && channelSettings.IsExcluded)
                return;

            // Cross-worker guard: skip if this message is a reaction-role target
            var isReactionRoleMessage = await db.ReactionRoleRules
                .AnyAsync(r => r.MessageId == cachedMessage.Id && r.EmojiName == emojiName);
            if (isReactionRoleMessage)
                return;

            // 9. Rate limiter check
            var planTier = tenant.GetTranslationTier();
            if (!rateLimiter.TryAcquire(guildId, planTier))
            {
                _logger.LogWarning("Rate limit hit for guild {GuildId} (tier {Tier}).", guildId, planTier);

                // Notify log channel if configured
                if (tenant.GuildSettings.LogChannelId.HasValue)
                {
                    await TrySendLogChannelError(scope, tenant.GuildSettings.LogChannelId.Value, guildId,
                        $"Rate limit reached for tier {planTier}. Translation skipped.");
                }
                return;
            }

            // 10. Translate
            var result = await translationRouter.TranslateAsync(
                tenant.Id,
                message.Content,
                targetLanguage);

            if (!result.Success)
            {
                _logger.LogWarning("Translation failed for guild {GuildId}: {Error}", guildId, result.ErrorMessage);

                if (tenant.GuildSettings.LogChannelId.HasValue)
                {
                    await TrySendLogChannelError(scope, tenant.GuildSettings.LogChannelId.Value, guildId,
                        $"Translation failed: {result.ErrorMessage}");
                }
                return;
            }

            // Mark dedup cache
            _dedupCache[dedupKey] = DateTime.UtcNow;

            // Cleanup stale dedup entries periodically
            CleanupDedupCache();

            // 11. Deliver translation based on mode
            var langTag = targetLanguage.ToUpperInvariant();
            var authorAvatarUrl = message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl();

            if (tenant.GuildSettings.UseThreadReplies)
            {
                // Thread reply mode: create/get thread on original message and post embed there
                await DeliverViaThread(textChannel, message, result.TranslatedText, langTag, result.ProviderUsed.ToString());
            }
            else if (tenant.GuildSettings.UseEmbedMode)
            {
                // Embed mode: send as embed in the same channel
                await DeliverViaEmbed(textChannel, message, result.TranslatedText, langTag, result.ProviderUsed.ToString());
            }
            else
            {
                // Default: webhook mode
                var webhookContent = $"{result.TranslatedText}\n🌐 {langTag}";
                await _webhookService.SendAsUserAsync(
                    textChannel.Id,
                    message.Author.Username,
                    authorAvatarUrl,
                    webhookContent);
            }

            // 12. Write TranslationLog + AuditLog
            var reactingUserId = reaction.UserId;

            var translationLog = new TranslationLog
            {
                TenantId = tenant.Id,
                DiscordGuildId = guildId,
                DiscordChannelId = textChannel.Id,
                DiscordUserId = reactingUserId,
                SourceLanguage = result.DetectedSourceLanguage,
                TargetLanguage = targetLanguage,
                CharacterCount = result.CharacterCount,
                ProviderUsed = result.ProviderUsed.ToString(),
                UsedCredits = false,
                LatencyMs = result.LatencyMs,
                Success = true
            };
            db.TranslationLogs.Add(translationLog);

            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                DiscordUserId = reactingUserId,
                Action = AuditAction.TranslationPerformed,
                Details = $"Translated {result.CharacterCount} chars to {targetLanguage} via {result.ProviderUsed} in channel {textChannel.Id}."
            });

            await db.SaveChangesAsync();

            // 13. Translation quality voting: add thumbs reactions to the translated message
            try
            {
                await message.AddReactionAsync(new Emoji("👍"));
                await message.AddReactionAsync(new Emoji("👎"));
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Could not add voting reactions to message {MessageId}.", message.Id);
            }

            // 14. Log channel delivery
            if (tenant.GuildSettings.LogChannelId.HasValue)
            {
                await TrySendTranslationLog(scope, tenant.GuildSettings.LogChannelId.Value, guildId,
                    textChannel.Id, result.DetectedSourceLanguage, targetLanguage,
                    result.CharacterCount, result.ProviderUsed.ToString());
            }

            _logger.LogInformation(
                "Translated message {MessageId} to {Lang} for guild {GuildId} ({Chars} chars, {Provider}).",
                message.Id, targetLanguage, guildId, result.CharacterCount, result.ProviderUsed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling reaction on message {MessageId}.", cachedMessage.Id);
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<IErrorLogService>();
                await errorLogService.LogErrorAsync(
                    source: "ReactionAddedHandler",
                    message: ex.Message,
                    stackTrace: ex.StackTrace,
                    context: $"MessageId={cachedMessage.Id}");
            }
            catch { /* prevent error logging from masking original exception */ }
        }
    }

    private static async Task DeliverViaThread(ITextChannel textChannel, IUserMessage message, string translatedText, string langTag, string provider)
    {
        IThreadChannel? thread = null;

        var guild = textChannel.Guild as SocketGuild;
        if (guild is not null)
        {
            thread = guild.ThreadChannels.FirstOrDefault(t => t.Id == message.Id);
        }

        thread ??= await textChannel.CreateThreadAsync(
            $"Translations",
            ThreadType.PublicThread,
            message: message);

        var embed = new EmbedBuilder()
            .WithDescription(translatedText)
            .WithFooter($"🌐 {langTag} • {provider}")
            .WithColor(Color.Blue)
            .WithTimestamp(DateTimeOffset.UtcNow)
            .Build();

        await thread.SendMessageAsync(embed: embed);
    }

    private static async Task DeliverViaEmbed(ITextChannel textChannel, IUserMessage message, string translatedText, string langTag, string provider)
    {
        var embed = new EmbedBuilder()
            .WithAuthor(message.Author.Username, message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
            .WithDescription(translatedText)
            .WithFooter($"🌐 {langTag} • {provider}")
            .WithColor(Color.Blue)
            .WithTimestamp(DateTimeOffset.UtcNow)
            .Build();

        await textChannel.SendMessageAsync(
            embed: embed,
            messageReference: new MessageReference(message.Id));
    }

    private async Task TrySendTranslationLog(IServiceScope scope, ulong logChannelId, ulong guildId,
        ulong channelId, string sourceLanguage, string targetLanguage, int characterCount, string provider)
    {
        try
        {
            var logService = scope.ServiceProvider.GetRequiredService<ILogChannelService>();
            await logService.SendTranslationLogAsync(logChannelId, guildId, channelId, sourceLanguage, targetLanguage, characterCount, provider);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to send translation log to channel {LogChannelId}.", logChannelId);
        }
    }

    private async Task TrySendLogChannelError(IServiceScope scope, ulong logChannelId, ulong guildId, string error)
    {
        try
        {
            var logService = scope.ServiceProvider.GetRequiredService<ILogChannelService>();
            await logService.SendErrorLogAsync(logChannelId, guildId, error);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to send error log to channel {LogChannelId}.", logChannelId);
        }
    }

    private static void CleanupDedupCache()
    {
        if (_dedupCache.Count < 100)
            return;

        var cutoff = DateTime.UtcNow - DedupWindow;
        var staleKeys = _dedupCache.Where(kvp => kvp.Value < cutoff).Select(kvp => kvp.Key).ToList();
        foreach (var key in staleKeys)
        {
            _dedupCache.TryRemove(key, out _);
        }
    }
}
