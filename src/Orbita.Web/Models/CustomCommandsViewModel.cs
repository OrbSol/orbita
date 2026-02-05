namespace Orbita.Web.Models;

public class CustomCommandsViewModel
{
    public string GuildName { get; set; } = string.Empty;
    public bool CustomCommandsEnabled { get; set; }
    public string CommandPrefix { get; set; } = "!";
    public int MaxCommands { get; set; }
    public List<CustomCommandEntry> Commands { get; set; } = [];

    // New command form fields
    public string? NewTrigger { get; set; }
    public string? NewResponse { get; set; }
    public bool NewIsEmbed { get; set; }
    public ulong? NewRequiredRoleId { get; set; }
}

public class CustomCommandEntry
{
    public int Id { get; set; }
    public string Trigger { get; set; } = string.Empty;
    public string Response { get; set; } = string.Empty;
    public bool IsEmbed { get; set; }
    public ulong? RequiredRoleId { get; set; }
    public int UsageCount { get; set; }
}
