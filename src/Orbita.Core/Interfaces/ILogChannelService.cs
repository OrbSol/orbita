namespace Orbita.Core.Interfaces;

public interface ILogChannelService
{
    Task SendTranslationLogAsync(ulong logChannelId, ulong guildId, ulong channelId, string sourceLanguage, string targetLanguage, int characterCount, string provider);
    Task SendErrorLogAsync(ulong logChannelId, ulong guildId, string error);
    Task SendCommunityLogAsync(ulong logChannelId, ulong guildId, string title, string description, uint color);
    Task SendAutoModLogAsync(ulong logChannelId, ulong guildId, string title, string description);
    Task SendLevelUpLogAsync(ulong logChannelId, ulong guildId, string title, string description);
}
