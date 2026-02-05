namespace Orbita.Web.Models;

public class DebugTranslateViewModel
{
    public string? InputText { get; set; }
    public string TargetLanguage { get; set; } = "es";
    public string? TranslatedText { get; set; }
    public string? DetectedSourceLanguage { get; set; }
    public string? Provider { get; set; }
    public int? LatencyMs { get; set; }
    public int? CharacterCount { get; set; }
    public bool? Success { get; set; }
    public string? ErrorMessage { get; set; }
}
