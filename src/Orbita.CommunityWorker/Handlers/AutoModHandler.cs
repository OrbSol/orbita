using System.Text.RegularExpressions;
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

public class AutoModHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogChannelService _logChannelService;
    private readonly ILogger<AutoModHandler> _logger;

    public AutoModHandler(
        IServiceProvider serviceProvider,
        ILogChannelService logChannelService,
        ILogger<AutoModHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logChannelService = logChannelService;
        _logger = logger;
    }

    public async Task<bool> HandleMessageForAutoModAsync(SocketMessage message)
    {
        try
        {
            if (message.Author.IsBot)
                return false;

            if (message.Channel is not SocketTextChannel textChannel)
                return false;

            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var tenant = await db.Tenants
                .Include(t => t.GuildSettings!)
                    .ThenInclude(gs => gs.AutoModRules)
                .Include(t => t.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .Include(t => t.ModuleSelections)
                .FirstOrDefaultAsync(t => t.DiscordGuildId == textChannel.Guild.Id && t.IsActive);

            if (tenant?.GuildSettings is null)
                return false;

            var gs = tenant.GuildSettings;
            if (!gs.AutoModEnabled)
                return false;

            // Plan gate: Bot Basic+ required with Moderation module
            var botTier = tenant.GetBotTier();
            if (botTier < PlanTier.Basic)
                return false;
            if (!tenant.HasModule(FeatureModule.Moderation))
                return false;

            var rules = gs.AutoModRules.Where(r => r.IsEnabled).ToList();

            // Basic tier: max 5 text rules, no regex
            if (botTier == PlanTier.Basic)
                rules = rules.Where(r => !r.IsRegex).Take(5).ToList();

            foreach (var rule in rules)
            {
                bool matches;

                if (rule.IsRegex)
                {
                    // Elite required for regex
                    if (botTier < PlanTier.Elite)
                        continue;

                    try
                    {
                        matches = Regex.IsMatch(message.Content, rule.Pattern,
                            RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        _logger.LogWarning("Regex timeout for pattern {Pattern} in guild {GuildId}.", rule.Pattern, textChannel.Guild.Id);
                        continue;
                    }
                    catch (ArgumentException)
                    {
                        _logger.LogWarning("Invalid regex pattern {Pattern} in guild {GuildId}.", rule.Pattern, textChannel.Guild.Id);
                        continue;
                    }
                }
                else
                {
                    matches = message.Content.Contains(rule.Pattern, StringComparison.OrdinalIgnoreCase);
                }

                if (!matches)
                    continue;

                // Execute action
                var action = rule.Action;

                // Basic tier: only Warn and Delete
                if (botTier == PlanTier.Basic && (action == AutoModAction.Mute || action == AutoModAction.Kick))
                    action = AutoModAction.Delete;

                await ExecuteActionAsync(message, textChannel, action, rule.Reason);

                // Audit log
                db.AuditLogs.Add(new AuditLog
                {
                    TenantId = tenant.Id,
                    DiscordUserId = message.Author.Id,
                    Action = AuditAction.AutoModTriggered,
                    Details = $"Auto-mod triggered: Pattern='{rule.Pattern}', Action={action}, User={message.Author.Username}",
                    CreatedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync();

                if (gs.LogChannelId.HasValue)
                {
                    await _logChannelService.SendAutoModLogAsync(
                        gs.LogChannelId.Value, textChannel.Guild.Id,
                        "Auto-Mod Triggered",
                        $"**User:** {message.Author.Username}\n**Pattern:** {rule.Pattern}\n**Action:** {action}\n**Channel:** #{textChannel.Name}");
                }

                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in auto-mod handler.");
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<IErrorLogService>();
                await errorLogService.LogErrorAsync("AutoModHandler", ex.Message, ex.StackTrace,
                    $"MessageId={message.Id}");
            }
            catch { }
            return false;
        }
    }

    private static async Task ExecuteActionAsync(SocketMessage message, SocketTextChannel channel, AutoModAction action, string? reason)
    {
        switch (action)
        {
            case AutoModAction.Delete:
                await message.DeleteAsync();
                break;

            case AutoModAction.Warn:
                try
                {
                    var dmChannel = await message.Author.CreateDMChannelAsync();
                    await dmChannel.SendMessageAsync(
                        $"Your message in **{channel.Guild.Name}** was flagged by auto-mod. {(string.IsNullOrEmpty(reason) ? "" : $"Reason: {reason}")}");
                }
                catch { }
                break;

            case AutoModAction.Mute:
                if (message.Author is SocketGuildUser guildUserMute)
                {
                    await guildUserMute.SetTimeOutAsync(TimeSpan.FromMinutes(10),
                        new RequestOptions { AuditLogReason = reason ?? "Auto-mod rule triggered" });
                }
                await message.DeleteAsync();
                break;

            case AutoModAction.Kick:
                if (message.Author is SocketGuildUser guildUserKick)
                {
                    await guildUserKick.KickAsync(reason ?? "Auto-mod rule triggered");
                }
                break;
        }
    }
}
