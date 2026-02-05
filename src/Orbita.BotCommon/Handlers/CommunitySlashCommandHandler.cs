using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;

namespace Orbita.BotCommon.Handlers;

public class CommunitySlashCommandHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CommunitySlashCommandHandler> _logger;

    public CommunitySlashCommandHandler(
        IServiceProvider serviceProvider,
        ILogger<CommunitySlashCommandHandler> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task HandleSlashCommandAsync(SocketSlashCommand command)
    {
        try
        {
            switch (command.Data.Name)
            {
                case "orbita-rank":
                    await HandleRankAsync(command);
                    break;
                case "orbita-leaderboard":
                    await HandleLeaderboardAsync(command);
                    break;
                case "orbita-roles":
                    await HandleRolesAsync(command);
                    break;
                default:
                    return; // Not our command — ignore
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling slash command {Command}", command.Data.Name);
            try
            {
                using var errorScope = _serviceProvider.CreateScope();
                var errorLogService = errorScope.ServiceProvider.GetRequiredService<IErrorLogService>();
                await errorLogService.LogErrorAsync(
                    source: "CommunitySlashCommandHandler",
                    message: ex.Message,
                    stackTrace: ex.StackTrace,
                    context: $"Command={command.Data.Name}, GuildId={command.GuildId}");
            }
            catch { }
            await command.RespondAsync("An error occurred processing your command.", ephemeral: true);
        }
    }

    private async Task HandleRankAsync(SocketSlashCommand command)
    {
        if (command.GuildId is not { } guildId)
        {
            await command.RespondAsync("This command can only be used in a server.", ephemeral: true);
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.DiscordGuildId == guildId);
        if (tenant is null)
        {
            await command.RespondAsync("Server not configured.", ephemeral: true);
            return;
        }

        var targetUser = command.Data.Options.FirstOrDefault(o => o.Name == "user")?.Value as SocketUser
            ?? command.User;

        var userLevel = await db.UserLevels
            .FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.DiscordUserId == targetUser.Id);

        if (userLevel is null)
        {
            await command.RespondAsync($"{targetUser.Username} hasn't earned any XP yet.", ephemeral: true);
            return;
        }

        var nextLevelXp = XpRequiredForLevel(userLevel.Level + 1);
        var currentLevelXp = XpRequiredForLevel(userLevel.Level);
        var progress = nextLevelXp > currentLevelXp
            ? (double)(userLevel.XP - currentLevelXp) / (nextLevelXp - currentLevelXp) * 100
            : 100;

        var rank = await db.UserLevels
            .CountAsync(u => u.TenantId == tenant.Id && u.XP > userLevel.XP) + 1;

        var embed = new EmbedBuilder()
            .WithTitle($"◉ Rank — {targetUser.Username}")
            .WithColor(Constants.NebulaPurple)
            .WithThumbnailUrl(targetUser.GetAvatarUrl() ?? targetUser.GetDefaultAvatarUrl())
            .AddField("Level", userLevel.Level.ToString(), true)
            .AddField("XP", $"{userLevel.XP:N0}", true)
            .AddField("Rank", $"#{rank}", true)
            .AddField("Progress to Next Level", $"{progress:F1}% ({userLevel.XP - currentLevelXp:N0}/{nextLevelXp - currentLevelXp:N0} XP)", false)
            .WithTimestamp(DateTimeOffset.UtcNow)
            .Build();

        await command.RespondAsync(embed: embed, ephemeral: true);
    }

    private async Task HandleLeaderboardAsync(SocketSlashCommand command)
    {
        if (command.GuildId is not { } guildId)
        {
            await command.RespondAsync("This command can only be used in a server.", ephemeral: true);
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.DiscordGuildId == guildId);
        if (tenant is null)
        {
            await command.RespondAsync("Server not configured.", ephemeral: true);
            return;
        }

        var topUsers = await db.UserLevels
            .Where(u => u.TenantId == tenant.Id)
            .OrderByDescending(u => u.XP)
            .Take(10)
            .ToListAsync();

        if (topUsers.Count == 0)
        {
            await command.RespondAsync("No users have earned XP yet.", ephemeral: true);
            return;
        }

        var description = string.Join("\n", topUsers.Select((u, i) =>
            $"**#{i + 1}** {u.Username} — Level {u.Level} ({u.XP:N0} XP)"));

        var embed = new EmbedBuilder()
            .WithTitle("◉ Orbita — Leaderboard")
            .WithColor(Constants.NebulaPurple)
            .WithDescription(description)
            .WithFooter("Top 10 users by XP")
            .WithTimestamp(DateTimeOffset.UtcNow)
            .Build();

        await command.RespondAsync(embed: embed, ephemeral: true);
    }

    private async Task HandleRolesAsync(SocketSlashCommand command)
    {
        if (command.GuildId is not { } guildId)
        {
            await command.RespondAsync("This command can only be used in a server.", ephemeral: true);
            return;
        }

        await command.DeferAsync();

        var embed = new EmbedBuilder()
            .WithTitle("◉ Language Roles — React to get a role!")
            .WithColor(Constants.NebulaPurple)
            .WithDescription(
                "React with a flag emoji to get the corresponding language role:\n\n" +
                "\ud83c\uddea\ud83c\uddf8 Spanish | \ud83c\uddeb\ud83c\uddf7 French | \ud83c\udde9\ud83c\uddea German | \ud83c\uddef\ud83c\uddf5 Japanese\n" +
                "\ud83c\uddf0\ud83c\uddf7 Korean | \ud83c\udde8\ud83c\uddf3 Chinese | \ud83c\uddf5\ud83c\uddf9 Portuguese | \ud83c\uddee\ud83c\uddf9 Italian\n" +
                "\ud83c\uddf7\ud83c\uddfa Russian | \ud83c\udde6\ud83c\uddf7 Arabic")
            .WithFooter("Admins: Use the web dashboard to configure which roles are assigned for each emoji.")
            .WithTimestamp(DateTimeOffset.UtcNow)
            .Build();

        await command.FollowupAsync(embed: embed);
    }

    internal static long XpRequiredForLevel(int level) => (long)level * level * 100;
}
