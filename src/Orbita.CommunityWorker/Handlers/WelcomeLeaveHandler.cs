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

public class WelcomeLeaveHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogChannelService _logChannelService;
    private readonly ILogger<WelcomeLeaveHandler> _logger;

    private const uint WelcomeGreen = 0x2ECC71;
    private const uint LeaveRed = 0xE74C3C;

    public WelcomeLeaveHandler(
        IServiceProvider serviceProvider,
        ILogChannelService logChannelService,
        ILogger<WelcomeLeaveHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logChannelService = logChannelService;
        _logger = logger;
    }

    public async Task HandleUserJoinedAsync(SocketGuildUser user)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var tenant = await db.Tenants
                .AsNoTracking()
                .Include(t => t.GuildSettings)
                .Include(t => t.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .Include(t => t.ModuleSelections)
                .FirstOrDefaultAsync(t => t.DiscordGuildId == user.Guild.Id && t.IsActive);

            if (tenant?.GuildSettings is null)
                return;

            var gs = tenant.GuildSettings;
            if (!gs.WelcomeChannelId.HasValue || string.IsNullOrWhiteSpace(gs.WelcomeMessage))
                return;

            var channel = user.Guild.GetTextChannel(gs.WelcomeChannelId.Value);
            if (channel is null)
                return;

            var message = ReplaceTemplateVars(gs.WelcomeMessage, user.Username, user.Guild.Name, user.Guild.MemberCount);

            // Embed features require Community module; plain text stays free
            var useEmbed = gs.WelcomeEmbedEnabled && tenant.HasModule(FeatureModule.Community);

            if (useEmbed)
            {
                var embed = new EmbedBuilder()
                    .WithTitle("Welcome!")
                    .WithColor(WelcomeGreen)
                    .WithDescription(message)
                    .WithThumbnailUrl(user.GetAvatarUrl() ?? user.GetDefaultAvatarUrl())
                    .WithTimestamp(DateTimeOffset.UtcNow)
                    .Build();

                await channel.SendMessageAsync(embed: embed);
            }
            else
            {
                await channel.SendMessageAsync(message);
            }

            // Audit log
            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                DiscordUserId = user.Id,
                Action = AuditAction.WelcomeMessageSent,
                Details = $"Welcome message sent for {user.Username}.",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            if (gs.LogChannelId.HasValue)
            {
                await _logChannelService.SendCommunityLogAsync(
                    gs.LogChannelId.Value, user.Guild.Id,
                    "Member Joined", $"{user.Username} joined the server.", WelcomeGreen);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling user joined for guild {GuildId}.", user.Guild.Id);
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<IErrorLogService>();
                await errorLogService.LogErrorAsync("WelcomeLeaveHandler", ex.Message, ex.StackTrace,
                    $"UserJoined, GuildId={user.Guild.Id}, UserId={user.Id}");
            }
            catch { }
        }
    }

    public async Task HandleUserLeftAsync(SocketGuild guild, SocketUser user)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var tenant = await db.Tenants
                .AsNoTracking()
                .Include(t => t.GuildSettings)
                .Include(t => t.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .Include(t => t.ModuleSelections)
                .FirstOrDefaultAsync(t => t.DiscordGuildId == guild.Id && t.IsActive);

            if (tenant?.GuildSettings is null)
                return;

            var gs = tenant.GuildSettings;
            if (!gs.WelcomeChannelId.HasValue || string.IsNullOrWhiteSpace(gs.LeaveMessage))
                return;

            var channel = guild.GetTextChannel(gs.WelcomeChannelId.Value);
            if (channel is null)
                return;

            var message = ReplaceTemplateVars(gs.LeaveMessage, user.Username, guild.Name, guild.MemberCount);

            // Embed features require Community module; plain text stays free
            var useEmbed = gs.WelcomeEmbedEnabled && tenant.HasModule(FeatureModule.Community);

            if (useEmbed)
            {
                var embed = new EmbedBuilder()
                    .WithTitle("Goodbye!")
                    .WithColor(LeaveRed)
                    .WithDescription(message)
                    .WithTimestamp(DateTimeOffset.UtcNow)
                    .Build();

                await channel.SendMessageAsync(embed: embed);
            }
            else
            {
                await channel.SendMessageAsync(message);
            }

            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                DiscordUserId = user.Id,
                Action = AuditAction.LeaveMessageSent,
                Details = $"Leave message sent for {user.Username}.",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            if (gs.LogChannelId.HasValue)
            {
                await _logChannelService.SendCommunityLogAsync(
                    gs.LogChannelId.Value, guild.Id,
                    "Member Left", $"{user.Username} left the server.", LeaveRed);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling user left for guild {GuildId}.", guild.Id);
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<IErrorLogService>();
                await errorLogService.LogErrorAsync("WelcomeLeaveHandler", ex.Message, ex.StackTrace,
                    $"UserLeft, GuildId={guild.Id}, UserId={user.Id}");
            }
            catch { }
        }
    }

    internal static string ReplaceTemplateVars(string template, string username, string server, int memberCount)
    {
        return template
            .Replace("{username}", username)
            .Replace("{server}", server)
            .Replace("{membercount}", memberCount.ToString());
    }
}
