namespace Orbita.Web.Models;

public class GlossaryViewModel
{
    public string GuildName { get; set; } = "";
    public List<GlossaryTermEntry> Terms { get; set; } = [];
    public string? NewSourceTerm { get; set; }
    public string? NewTargetTerm { get; set; }
    public string NewTargetLanguage { get; set; } = "es";
}

public class GlossaryTermEntry
{
    public int Id { get; set; }
    public string SourceTerm { get; set; } = "";
    public string TargetTerm { get; set; } = "";
    public string TargetLanguage { get; set; } = "";
}
