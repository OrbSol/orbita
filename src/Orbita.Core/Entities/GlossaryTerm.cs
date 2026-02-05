namespace Orbita.Core.Entities;

public class GlossaryTerm
{
    public int Id { get; set; }
    public int GuildSettingsId { get; set; }
    public string SourceTerm { get; set; } = "";
    public string TargetTerm { get; set; } = "";
    public string TargetLanguage { get; set; } = "";

    public GuildSettings GuildSettings { get; set; } = null!;
}
