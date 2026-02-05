using Orbita.Core.Enums;

namespace Orbita.Core.Interfaces;

public record TranslationResult(
    string TranslatedText,
    string DetectedSourceLanguage,
    int CharacterCount,
    TranslationProvider ProviderUsed,
    int LatencyMs,
    bool Success,
    string? ErrorMessage = null);

public interface ITranslationProvider
{
    TranslationProvider ProviderType { get; }
    Task<TranslationResult> TranslateAsync(string text, string targetLanguage, string? sourceLanguage = null, CancellationToken cancellationToken = default);
}
