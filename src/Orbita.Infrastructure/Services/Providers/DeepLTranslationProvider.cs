using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Orbita.Core.Enums;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Configuration;

namespace Orbita.Infrastructure.Services.Providers;

public class DeepLTranslationProvider : ITranslationProvider
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly DeepLOptions _options;
    private readonly ILogger<DeepLTranslationProvider> _logger;

    public DeepLTranslationProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<DeepLOptions> options,
        ILogger<DeepLTranslationProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public TranslationProvider ProviderType => TranslationProvider.DeepL;

    public async Task<TranslationResult> TranslateAsync(
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            var client = _httpClientFactory.CreateClient("DeepL");

            var payload = new Dictionary<string, object>
            {
                ["text"] = new[] { text },
                ["target_lang"] = targetLanguage.ToUpperInvariant()
            };

            if (!string.IsNullOrEmpty(sourceLanguage))
                payload["source_lang"] = sourceLanguage.ToUpperInvariant();

            var request = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };
            request.Headers.Add("Authorization", $"DeepL-Auth-Key {_options.ApiKey}");

            var response = await client.SendAsync(request, cancellationToken);
            sw.Stop();

            if ((int)response.StatusCode == 429)
            {
                _logger.LogWarning("DeepL rate limited (429)");
                return new TranslationResult(
                    string.Empty, string.Empty, text.Length,
                    TranslationProvider.DeepL, (int)sw.ElapsedMilliseconds,
                    Success: false, ErrorMessage: "Rate limited by DeepL");
            }

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("DeepL returned {StatusCode}: {Body}", response.StatusCode, errorBody);
                return new TranslationResult(
                    string.Empty, string.Empty, text.Length,
                    TranslationProvider.DeepL, (int)sw.ElapsedMilliseconds,
                    Success: false, ErrorMessage: $"DeepL error: {response.StatusCode}");
            }

            var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            var translation = json.GetProperty("translations")[0];
            var translatedText = translation.GetProperty("text").GetString()!;
            var detectedLanguage = sourceLanguage ?? string.Empty;

            if (translation.TryGetProperty("detected_source_language", out var detected))
                detectedLanguage = detected.GetString()?.ToLowerInvariant() ?? string.Empty;

            _logger.LogDebug("DeepL translated {CharCount} chars in {LatencyMs}ms", text.Length, sw.ElapsedMilliseconds);

            return new TranslationResult(
                translatedText, detectedLanguage, text.Length,
                TranslationProvider.DeepL, (int)sw.ElapsedMilliseconds,
                Success: true);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "DeepL exception");
            return new TranslationResult(
                string.Empty, string.Empty, text.Length,
                TranslationProvider.DeepL, (int)sw.ElapsedMilliseconds,
                Success: false, ErrorMessage: ex.Message);
        }
    }
}
