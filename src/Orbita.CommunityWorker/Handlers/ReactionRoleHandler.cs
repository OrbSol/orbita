using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orbita.Infrastructure.Data;

namespace Orbita.CommunityWorker.Handlers;

public class ReactionRoleHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ReactionRoleHandler> _logger;

    public ReactionRoleHandler(IServiceProvider serviceProvider, ILogger<ReactionRoleHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<bool> HandleReactionAddedAsync(
        Cacheable<IUserMessage, ulong> cachedMessage,
        Cacheable<IMessageChannel, ulong> cachedChannel,
        SocketReaction reaction)
    {
        try
        {
            if (reaction.User.IsSpecified && reaction.User.Value.IsBot)
                return false;

            var channel = await cachedChannel.GetOrDownloadAsync();
            if (channel is not SocketTextChannel textChannel)
                return false;

            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var emojiName = reaction.Emote.Name;
            var messageId = cachedMessage.Id;

            var rule = await db.ReactionRoleRules
                .Include(r => r.GuildSettings)
                    .ThenInclude(gs => gs.AllowedAssignableRoles)
                .FirstOrDefaultAsync(r => r.MessageId == messageId && r.EmojiName == emojiName);

            if (rule is null)
                return false;

            if (!rule.GuildSettings.ReactionRolesEnabled)
                return false;

            // Validate role is in AllowedAssignableRoles
            var isAllowed = rule.GuildSettings.AllowedAssignableRoles
                .Any(a => a.RoleId == rule.RoleId);

            if (!isAllowed)
            {
                _logger.LogWarning("Role {RoleId} is not in AllowedAssignableRoles for guild settings {GsId}.", rule.RoleId, rule.GuildSettingsId);
                return true;
            }

            var guild = textChannel.Guild;
            var user = guild.GetUser(reaction.UserId);
            if (user is null)
                return true;

            var role = guild.GetRole(rule.RoleId);
            if (role is null)
            {
                _logger.LogWarning("Role {RoleId} not found in guild {GuildId}.", rule.RoleId, guild.Id);
                return true;
            }

            await user.AddRoleAsync(role);
            _logger.LogInformation("Assigned role {RoleName} to user {UserId} in guild {GuildId}.", role.Name, user.Id, guild.Id);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling reaction role add.");
            return false;
        }
    }

    public async Task HandleReactionRemovedAsync(
        Cacheable<IUserMessage, ulong> cachedMessage,
        Cacheable<IMessageChannel, ulong> cachedChannel,
        SocketReaction reaction)
    {
        try
        {
            if (reaction.User.IsSpecified && reaction.User.Value.IsBot)
                return;

            var channel = await cachedChannel.GetOrDownloadAsync();
            if (channel is not SocketTextChannel textChannel)
                return;

            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var emojiName = reaction.Emote.Name;
            var messageId = cachedMessage.Id;

            var rule = await db.ReactionRoleRules
                .Include(r => r.GuildSettings)
                .FirstOrDefaultAsync(r => r.MessageId == messageId && r.EmojiName == emojiName);

            if (rule is null || !rule.GuildSettings.ReactionRolesEnabled)
                return;

            var guild = textChannel.Guild;
            var user = guild.GetUser(reaction.UserId);
            if (user is null)
                return;

            var role = guild.GetRole(rule.RoleId);
            if (role is null)
                return;

            await user.RemoveRoleAsync(role);
            _logger.LogInformation("Removed role {RoleName} from user {UserId} in guild {GuildId}.", role.Name, user.Id, guild.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling reaction role remove.");
        }
    }
}
