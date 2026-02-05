namespace Orbita.Web.Models;

public class AuditLogViewModel
{
    public string GuildName { get; set; } = string.Empty;
    public List<AuditLogEntry> Entries { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
