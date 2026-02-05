using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orbita.BotCommon;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Extensions;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;

namespace Orbita.CommunityWorker.Handlers;

public class CustomCommandHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogChannelService _logChannelService;
    private readonly ILogger<CustomCommandHandler> _logger;

    public CustomCommandHandler(
        IServiceProvider serviceProvider,
        ILogChannelService logChannelService,
        ILogger<CustomCommandHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logChannelService = logChannelService;
        _logger = logger;
    }

    public async Task<bool> HandleMessageForCommandAsync(SocketMessage message)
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
                    .ThenInclude(gs => gs.CustomCommands)
                .Include(t => t.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .Include(t => t.ModuleSelections)
                .FirstOrDefaultAsync(t => t.DiscordGuildId == textChannel.Guild.Id && t.IsActive);

            if (tenant?.GuildSettings is null)
                return false;

            var gs = tenant.GuildSettings;
            if (!gs.CustomCommandsEnabled)
                return false;

            // Check message starts with prefix
            if (!message.Content.StartsWith(gs.CommandPrefix, StringComparison.OrdinalIgnoreCase))
                return false;

            var trigger = message.Content[gs.CommandPrefix.Length..].Split(' ')[0].ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(trigger))
                return false;

            // Plan gate: Bot Basic+ required with Engagement module
            var botTier = tenant.GetBotTier();
            if (botTier < PlanTier.Basic)
                return false;
            if (!tenant.HasModule(FeatureModule.Engagement))
                return false;

            // Get available commands based on tier
            var commands = gs.CustomCommands.ToList();
            var maxCommands = botTier switch
            {
                PlanTier.Basic => 10,
                PlanTier.Pro => 10,
                _ => int.MaxValue // Elite = unlimited
            };

            var command = commands
                .Take(maxCommands)
                .FirstOrDefault(c => c.Trigger.Equals(trigger, StringComparison.OrdinalIgnoreCase));

            if (command is null)
                return false;

            // Check required role
            if (command.RequiredRoleId.HasValue && message.Author is SocketGuildUser guildUser)
            {
                if (!guildUser.Roles.Any(r => r.Id == command.RequiredRoleId.Value))
                {
                    await textChannel.SendMessageAsync("You don't have the required role to use this command.", messageReference: new MessageReference(message.Id));
                    return true;
                }
            }

            // Send response
            if (command.IsEmbed)
            {
                // Embed responses: Elite only
                if (botTier < PlanTier.Elite)
                {
                    await textChannel.SendMessageAsync(command.Response, messageReference: new MessageReference(message.Id));
                }
                else
                {
                    var embed = new EmbedBuilder()
                        .WithColor(Constants.NebulaPurple)
                        .WithDescription(command.Response)
                        .WithTimestamp(DateTimeOffset.UtcNow)
                        .Build();

                    await textChannel.SendMessageAsync(embed: embed, messageReference: new MessageReference(message.Id));
                }
            }
            else
            {
                await textChannel.SendMessageAsync(command.Response, messageReference: new MessageReference(message.Id));
            }

            // Increment usage count
            command.UsageCount++;
            await db.SaveChangesAsync();

            // Audit log
            db.AuditLogs.Add(new AuditLog
            {
                TenantId = tenant.Id,
                DiscordUserId = message.Author.Id,
                Action = AuditAction.CustomCommandExecuted,
                Details = $"Custom command '{command.Trigger}' executed by {message.Author.Username}.",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling custom command.");
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<IErrorLogService>();
                await errorLogService.LogErrorAsync("CustomCommandHandler", ex.Message, ex.StackTrace,
                    $"MessageId={message.Id}");
            }
            catch { }
            return false;
        }
    }
}
