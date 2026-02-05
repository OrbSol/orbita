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

public class LevelingHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogChannelService _logChannelService;
    private readonly ILogger<LevelingHandler> _logger;
    private static readonly Random _random = new();

    private const uint LevelUpGold = 0xF1C40F;

    public LevelingHandler(
        IServiceProvider serviceProvider,
        ILogChannelService logChannelService,
        ILogger<LevelingHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logChannelService = logChannelService;
        _logger = logger;
    }

    public static int CalculateLevel(long xp) => (int)Math.Floor(Math.Sqrt(xp / 100.0));

    public static long XpRequiredForLevel(int level) => (long)level * level * 100;

    public async Task HandleMessageForXpAsync(SocketMessage message)
    {
        try
        {
            if (message.Author.IsBot)
                return;

            if (message.Channel is not SocketTextChannel textChannel)
                return;

            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            var tenant = await db.Tenants
                .Include(t => t.GuildSettings!)
                    .ThenInclude(gs => gs.LevelRewards)
                .Include(t => t.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .Include(t => t.ModuleSelections)
                .FirstOrDefaultAsync(t => t.DiscordGuildId == textChannel.Guild.Id && t.IsActive);

            if (tenant?.GuildSettings is null)
                return;

            var gs = tenant.GuildSettings;
            if (!gs.LevelingEnabled)
                return;

            // Plan gate: Bot Basic+ required with Engagement module
            var botTier = tenant.GetBotTier();
            if (botTier < PlanTier.Basic)
                return;
            if (!tenant.HasModule(FeatureModule.Engagement))
                return;

            // Load or create user level
            var userLevel = await db.UserLevels
                .FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.DiscordUserId == message.Author.Id);

            if (userLevel is null)
            {
                userLevel = new UserLevel
                {
                    TenantId = tenant.Id,
                    DiscordUserId = message.Author.Id,
                    Username = message.Author.Username,
                    XP = 0,
                    Level = 0,
                    LastXpGrant = DateTime.MinValue,
                    CreatedAt = DateTime.UtcNow
                };
                db.UserLevels.Add(userLevel);
                await db.SaveChangesAsync();
            }

            // Check cooldown
            var cooldown = TimeSpan.FromSeconds(gs.XpCooldownSeconds);
            if (DateTime.UtcNow - userLevel.LastXpGrant < cooldown)
                return;

            // Grant random XP (15-25)
            var xpGrant = _random.Next(15, 26);
            var oldLevel = userLevel.Level;

            userLevel.XP += xpGrant;
            userLevel.Username = message.Author.Username;
            userLevel.LastXpGrant = DateTime.UtcNow;
            userLevel.Level = CalculateLevel(userLevel.XP);

            await db.SaveChangesAsync();

            // Check for level up
            if (userLevel.Level > oldLevel)
            {
                // Check for level rewards
                var reward = gs.LevelRewards.FirstOrDefault(r => r.Level == userLevel.Level);
                if (reward is not null && message.Author is SocketGuildUser guildUser)
                {
                    var role = textChannel.Guild.GetRole(reward.RoleId);
                    if (role is not null)
                    {
                        try
                        {
                            await guildUser.AddRoleAsync(role);
                            db.AuditLogs.Add(new AuditLog
                            {
                                TenantId = tenant.Id,
                                DiscordUserId = message.Author.Id,
                                Action = AuditAction.LevelRewardAssigned,
                                Details = $"Level {userLevel.Level} reward role '{reward.RoleName}' assigned to {message.Author.Username}.",
                                CreatedAt = DateTime.UtcNow
                            });
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to assign level reward role {RoleId} to user {UserId}.", reward.RoleId, message.Author.Id);
                        }
                    }
                }

                // Send level-up message
                var levelUpChannel = gs.LevelUpChannelId.HasValue
                    ? textChannel.Guild.GetTextChannel(gs.LevelUpChannelId.Value) ?? textChannel
                    : textChannel;

                var embed = new EmbedBuilder()
                    .WithTitle("Level Up!")
                    .WithColor(LevelUpGold)
                    .WithDescription($"Congratulations {message.Author.Mention}! You reached **Level {userLevel.Level}**!")
                    .WithThumbnailUrl(message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                    .WithTimestamp(DateTimeOffset.UtcNow)
                    .Build();

                await levelUpChannel.SendMessageAsync(embed: embed);

                db.AuditLogs.Add(new AuditLog
                {
                    TenantId = tenant.Id,
                    DiscordUserId = message.Author.Id,
                    Action = AuditAction.LevelUp,
                    Details = $"{message.Author.Username} leveled up to level {userLevel.Level}.",
                    CreatedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync();

                if (gs.LogChannelId.HasValue)
                {
                    await _logChannelService.SendLevelUpLogAsync(
                        gs.LogChannelId.Value, textChannel.Guild.Id,
                        "Level Up",
                        $"{message.Author.Username} reached level {userLevel.Level}.");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling XP grant.");
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<IErrorLogService>();
                await errorLogService.LogErrorAsync("LevelingHandler", ex.Message, ex.StackTrace,
                    $"MessageId={message.Id}");
            }
            catch { }
        }
    }
}
