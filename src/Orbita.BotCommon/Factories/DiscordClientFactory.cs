using Discord;
using Discord.WebSocket;

namespace Orbita.BotCommon.Factories;

public static class DiscordClientFactory
{
    public static DiscordSocketClient Create(LogSeverity logLevel = LogSeverity.Info)
    {
        var config = new DiscordSocketConfig
        {
            GatewayIntents = GatewayIntents.Guilds
                | GatewayIntents.GuildMessages
                | GatewayIntents.GuildMessageReactions
                | GatewayIntents.MessageContent
                | GatewayIntents.GuildMembers,
            LogLevel = logLevel
        };

        return new DiscordSocketClient(config);
    }
}
