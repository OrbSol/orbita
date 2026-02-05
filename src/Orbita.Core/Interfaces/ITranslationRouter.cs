namespace Orbita.Core.Interfaces;

public interface ITranslationRouter
{
    Task<TranslationResult> TranslateAsync(int tenantId, string text, string targetLanguage, string? sourceLanguage = null, CancellationToken cancellationToken = default);
}
