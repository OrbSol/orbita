namespace Orbita.Core.Interfaces;

public interface IWebhookService
{
    Task SendAsUserAsync(ulong channelId, string username, string avatarUrl, string content);
}
