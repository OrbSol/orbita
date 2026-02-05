namespace Orbita.BotCommon.Configuration;

public class BotWorkerOptions
{
    public const string SectionName = "Discord";

    public string BotToken { get; set; } = string.Empty;
    public string LogLevel { get; set; } = "Info";
}
