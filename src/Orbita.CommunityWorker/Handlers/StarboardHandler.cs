using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Extensions;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;

namespace Orbita.CommunityWorker.Handlers;

public class StarboardHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogChannelService _logChannelService;
    private readonly ILogger<StarboardHandler> _logger;

    private const uint StarboardGold = 0xF1C40F;

    public StarboardHandler(
        IServiceProvider serviceProvider,
        ILogChannelService logChannelService,
        ILogger<StarboardHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logChannelService = logChannelService;
        _logger = logger;
    }

    public async Task HandleReactionForStarboardAsync(
        Cacheable<IUserMessage, ulong> cachedMessage,
        Cacheable<IMessageChannel, ulong> cachedChannel,
        SocketReaction reaction)
    {
        try
        {
            var channel = await cachedChannel.GetOrDownloadAsync();
            if (channel is not SocketTextChannel textChannel)
                return;

            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var tenant = await db.Tenants
                .Include(t => t.GuildSettings)
                .Include(t => t.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .Include(t => t.ModuleSelections)
                .FirstOrDefaultAsync(t => t.DiscordGuildId == textChannel.Guild.Id && t.IsActive);

            if (tenant?.GuildSettings is null)
                return;

            var gs = tenant.GuildSettings;

            // Plan gate: Bot Basic+ required with Community module
            var botTier = tenant.GetBotTier();
            if (botTier < PlanTier.Basic)
                return;
            if (!tenant.HasModule(FeatureModule.Community))
                return;

            if (!gs.StarboardChannelId.HasValue)
                return;

            // Check emoji matches
            var emojiName = reaction.Emote.Name;
            if (emojiName != gs.StarboardEmoji && emojiName != "⭐")
                return;

            var message = await cachedMessage.GetOrDownloadAsync();
            if (message is null)
                return;

            // Count reactions matching the starboard emoji
            var starReaction = message.Reactions
                .FirstOrDefault(r => r.Key.Name == gs.StarboardEmoji || r.Key.Name == "⭐");

            var starCount = starReaction.Value.ReactionCount;
            if (starCount < gs.StarboardThreshold)
                return;

            var existingEntry = await db.StarboardEntries
                .FirstOrDefaultAsync(s => s.GuildSettingsId == gs.Id && s.OriginalMessageId == message.Id);

            var starboardChannel = textChannel.Guild.GetTextChannel(gs.StarboardChannelId.Value);
            if (starboardChannel is null)
                return;

            if (existingEntry is null)
            {
                // Create new starboard post
                var embed = BuildStarboardEmbed(message, starCount, textChannel);
                var starboardMsg = await starboardChannel.SendMessageAsync(embed: embed);

                db.StarboardEntries.Add(new StarboardEntry
                {
                    GuildSettingsId = gs.Id,
                    OriginalMessageId = message.Id,
                    StarboardMessageId = starboardMsg.Id,
                    StarCount = starCount,
                    CreatedAt = DateTime.UtcNow
                });

                db.AuditLogs.Add(new AuditLog
                {
                    TenantId = tenant.Id,
                    DiscordUserId = message.Author.Id,
                    Action = AuditAction.StarboardPosted,
                    Details = $"Message by {message.Author.Username} posted to starboard with {starCount} stars.",
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                // Update existing starboard post
                existingEntry.StarCount = starCount;

                try
                {
                    if (await starboardChannel.GetMessageAsync(existingEntry.StarboardMessageId) is IUserMessage starboardMsg)
                    {
                        var embed = BuildStarboardEmbed(message, starCount, textChannel);
                        await starboardMsg.ModifyAsync(m => m.Embed = embed);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not update starboard message {MessageId}.", existingEntry.StarboardMessageId);
                }
            }

            await db.SaveChangesAsync();

            if (gs.LogChannelId.HasValue)
            {
                await _logChannelService.SendCommunityLogAsync(
                    gs.LogChannelId.Value, textChannel.Guild.Id,
                    "Starboard Update", $"Message by {message.Author.Username} has {starCount} stars.", StarboardGold);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling starboard reaction.");
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<IErrorLogService>();
                await errorLogService.LogErrorAsync("StarboardHandler", ex.Message, ex.StackTrace,
                    $"ReactionAdded, MessageId={cachedMessage.Id}");
            }
            catch { }
        }
    }

    private static Embed BuildStarboardEmbed(IUserMessage message, int starCount, SocketTextChannel channel)
    {
        var builder = new EmbedBuilder()
            .WithAuthor(message.Author.Username, message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
            .WithColor(StarboardGold)
            .WithTimestamp(message.Timestamp)
            .WithFooter($"⭐ {starCount} | #{channel.Name}");

        if (!string.IsNullOrWhiteSpace(message.Content))
            builder.WithDescription(message.Content.Length > 1024 ? message.Content[..1021] + "..." : message.Content);

        var imageAttachment = message.Attachments.FirstOrDefault(a =>
            a.Filename.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            a.Filename.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
            a.Filename.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
            a.Filename.EndsWith(".gif", StringComparison.OrdinalIgnoreCase));

        if (imageAttachment is not null)
            builder.WithImageUrl(imageAttachment.Url);

        builder.AddField("Source", $"[Jump to message](https://discord.com/channels/{channel.Guild.Id}/{channel.Id}/{message.Id})");

        return builder.Build();
    }
}
