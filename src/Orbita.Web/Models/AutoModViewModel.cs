using Orbita.Core.Enums;

namespace Orbita.Web.Models;

public class AutoModViewModel
{
    public string GuildName { get; set; } = string.Empty;
    public bool AutoModEnabled { get; set; }
    public List<AutoModRuleEntry> Rules { get; set; } = [];

    // New rule form fields
    public string? NewPattern { get; set; }
    public bool NewIsRegex { get; set; }
    public AutoModAction NewAction { get; set; } = AutoModAction.Delete;
    public string? NewReason { get; set; }
}

public class AutoModRuleEntry
{
    public int Id { get; set; }
    public string Pattern { get; set; } = string.Empty;
    public bool IsRegex { get; set; }
    public AutoModAction Action { get; set; }
    public string? Reason { get; set; }
    public bool IsEnabled { get; set; }
}
