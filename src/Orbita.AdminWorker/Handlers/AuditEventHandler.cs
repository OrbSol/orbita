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

namespace Orbita.AdminWorker.Handlers;

public class AuditEventHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogChannelService _logChannelService;
    private readonly ILogger<AuditEventHandler> _logger;

    private const uint AmberColor = 0xF39C12;
    private const uint RedColor = 0xE74C3C;
    private const uint BlueColor = 0x3498DB;

    public AuditEventHandler(
        IServiceProvider serviceProvider,
        ILogChannelService logChannelService,
        ILogger<AuditEventHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logChannelService = logChannelService;
        _logger = logger;
    }

    public async Task HandleMessageUpdatedAsync(
        Cacheable<IMessage, ulong> before,
        SocketMessage after,
        ISocketMessageChannel channel)
    {
        try
        {
            if (after.Author.IsBot)
                return;

            if (channel is not SocketTextChannel textChannel)
                return;

            var beforeMsg = await before.GetOrDownloadAsync();
            if (beforeMsg?.Content == after.Content)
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

            var botTier = tenant.GetBotTier();
            if (botTier < PlanTier.Basic)
                return;
            if (!tenant.HasModule(FeatureModule.Moderation))
                return;
            if (botTier < PlanTier.Elite)
                return;

            var gs = tenant.GuildSettings;

            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                DiscordUserId = after.Author.Id,
                Action = AuditAction.MessageEdited,
                Details = $"Message edited in #{textChannel.Name}. Before: {Truncate(beforeMsg?.Content, 200)} | After: {Truncate(after.Content, 200)}",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            if (gs.LogChannelId.HasValue)
            {
                await _logChannelService.SendCommunityLogAsync(
                    gs.LogChannelId.Value, textChannel.Guild.Id,
                    "Message Edited",
                    $"**Author:** {after.Author.Username}\n**Channel:** #{textChannel.Name}\n**Before:** {Truncate(beforeMsg?.Content, 300)}\n**After:** {Truncate(after.Content, 300)}",
                    AmberColor);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling message updated.");
            await LogErrorSafe(ex, "MessageUpdated");
        }
    }

    public async Task HandleMessageDeletedAsync(
        Cacheable<IMessage, ulong> cachedMessage,
        Cacheable<IMessageChannel, ulong> cachedChannel)
    {
        try
        {
            var channel = await cachedChannel.GetOrDownloadAsync();
            if (channel is not SocketTextChannel textChannel)
                return;

            var message = await cachedMessage.GetOrDownloadAsync();
            if (message?.Author?.IsBot == true)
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

            var botTier = tenant.GetBotTier();
            if (botTier < PlanTier.Basic)
                return;
            if (!tenant.HasModule(FeatureModule.Moderation))
                return;
            if (botTier < PlanTier.Elite)
                return;

            var gs = tenant.GuildSettings;

            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                DiscordUserId = message?.Author?.Id,
                Action = AuditAction.MessageDeleted,
                Details = $"Message deleted in #{textChannel.Name}. Content: {Truncate(message?.Content, 300)}",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            if (gs.LogChannelId.HasValue)
            {
                await _logChannelService.SendCommunityLogAsync(
                    gs.LogChannelId.Value, textChannel.Guild.Id,
                    "Message Deleted",
                    $"**Author:** {message?.Author?.Username ?? "Unknown"}\n**Channel:** #{textChannel.Name}\n**Content:** {Truncate(message?.Content, 300)}",
                    RedColor);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling message deleted.");
            await LogErrorSafe(ex, "MessageDeleted");
        }
    }

    public async Task HandleGuildMemberUpdatedAsync(
        Cacheable<SocketGuildUser, ulong> before,
        SocketGuildUser after)
    {
        try
        {
            var beforeUser = await before.GetOrDownloadAsync();
            if (beforeUser is null)
                return;

            var addedRoles = after.Roles.Except(beforeUser.Roles).ToList();
            var removedRoles = beforeUser.Roles.Except(after.Roles).ToList();

            if (addedRoles.Count == 0 && removedRoles.Count == 0)
                return;

            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var tenant = await db.Tenants
                .Include(t => t.GuildSettings)
                .Include(t => t.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .Include(t => t.ModuleSelections)
                .FirstOrDefaultAsync(t => t.DiscordGuildId == after.Guild.Id && t.IsActive);

            if (tenant?.GuildSettings is null)
                return;

            var botTier = tenant.GetBotTier();
            if (botTier < PlanTier.Basic)
                return;
            if (!tenant.HasModule(FeatureModule.Moderation))
                return;
            if (botTier < PlanTier.Elite)
                return;

            var gs = tenant.GuildSettings;
            var details = new List<string>();

            if (addedRoles.Count > 0)
                details.Add($"Added: {string.Join(", ", addedRoles.Select(r => r.Name))}");
            if (removedRoles.Count > 0)
                details.Add($"Removed: {string.Join(", ", removedRoles.Select(r => r.Name))}");

            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                DiscordUserId = after.Id,
                Action = AuditAction.MemberRolesChanged,
                Details = $"Roles changed for {after.Username}: {string.Join("; ", details)}",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            if (gs.LogChannelId.HasValue)
            {
                await _logChannelService.SendCommunityLogAsync(
                    gs.LogChannelId.Value, after.Guild.Id,
                    "Member Roles Changed",
                    $"**User:** {after.Username}\n{string.Join("\n", details)}",
                    BlueColor);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling guild member updated.");
            await LogErrorSafe(ex, "GuildMemberUpdated");
        }
    }

    public async Task HandleUserJoinedAuditAsync(SocketGuildUser user)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var tenant = await db.Tenants
                .Include(t => t.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .Include(t => t.ModuleSelections)
                .FirstOrDefaultAsync(t => t.DiscordGuildId == user.Guild.Id && t.IsActive);

            if (tenant is null)
                return;

            var botTier = tenant.GetBotTier();
            if (botTier < PlanTier.Basic)
                return;
            if (!tenant.HasModule(FeatureModule.Moderation))
                return;

            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                DiscordUserId = user.Id,
                Action = AuditAction.MemberJoined,
                Details = $"{user.Username} joined the server.",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling user joined audit.");
            await LogErrorSafe(ex, "UserJoinedAudit");
        }
    }

    public async Task HandleUserLeftAuditAsync(SocketGuild guild, SocketUser user)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var tenant = await db.Tenants
                .Include(t => t.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .Include(t => t.ModuleSelections)
                .FirstOrDefaultAsync(t => t.DiscordGuildId == guild.Id && t.IsActive);

            if (tenant is null)
                return;

            var botTier = tenant.GetBotTier();
            if (botTier < PlanTier.Basic)
                return;
            if (!tenant.HasModule(FeatureModule.Moderation))
                return;

            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                DiscordUserId = user.Id,
                Action = AuditAction.MemberLeft,
                Details = $"{user.Username} left the server.",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling user left audit.");
            await LogErrorSafe(ex, "UserLeftAudit");
        }
    }

    private async Task LogErrorSafe(Exception ex, string context)
    {
        try
        {
            using var errorScope = _serviceProvider.CreateScope();
            var errorLogService = errorScope.ServiceProvider.GetRequiredService<IErrorLogService>();
            await errorLogService.LogErrorAsync("AuditEventHandler", ex.Message, ex.StackTrace, context);
        }
        catch { }
    }

    private static string? Truncate(string? text, int maxLength)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return text.Length <= maxLength ? text : text[..(maxLength - 3)] + "...";
    }
}
