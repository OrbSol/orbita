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

public class GoogleTranslationProvider : ITranslationProvider
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly GoogleTranslateOptions _options;
    private readonly ILogger<GoogleTranslationProvider> _logger;

    public GoogleTranslationProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<GoogleTranslateOptions> options,
        ILogger<GoogleTranslationProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public TranslationProvider ProviderType => TranslationProvider.GoogleCloudTranslate;

    public async Task<TranslationResult> TranslateAsync(
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            var client = _httpClientFactory.CreateClient("GoogleTranslate");

            var url = $"{_options.Endpoint}?key={_options.ApiKey}";

            var payload = new Dictionary<string, object>
            {
                ["q"] = text,
                ["target"] = targetLanguage
            };

            if (!string.IsNullOrEmpty(sourceLanguage))
                payload["source"] = sourceLanguage;

            var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };

            var response = await client.SendAsync(request, cancellationToken);
            sw.Stop();

            if ((int)response.StatusCode == 429)
            {
                _logger.LogWarning("Google Translate rate limited (429)");
                return new TranslationResult(
                    string.Empty, string.Empty, text.Length,
                    TranslationProvider.GoogleCloudTranslate, (int)sw.ElapsedMilliseconds,
                    Success: false, ErrorMessage: "Rate limited by Google Translate");
            }

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Google Translate returned {StatusCode}: {Body}", response.StatusCode, errorBody);
                return new TranslationResult(
                    string.Empty, string.Empty, text.Length,
                    TranslationProvider.GoogleCloudTranslate, (int)sw.ElapsedMilliseconds,
                    Success: false, ErrorMessage: $"Google Translate error: {response.StatusCode}");
            }

            var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            var translation = json.GetProperty("data").GetProperty("translations")[0];
            var translatedText = translation.GetProperty("translatedText").GetString()!;
            var detectedLanguage = sourceLanguage ?? string.Empty;

            if (translation.TryGetProperty("detectedSourceLanguage", out var detected))
                detectedLanguage = detected.GetString() ?? string.Empty;

            _logger.LogDebug("Google translated {CharCount} chars in {LatencyMs}ms", text.Length, sw.ElapsedMilliseconds);

            return new TranslationResult(
                translatedText, detectedLanguage, text.Length,
                TranslationProvider.GoogleCloudTranslate, (int)sw.ElapsedMilliseconds,
                Success: true);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "Google Translate exception");
            return new TranslationResult(
                string.Empty, string.Empty, text.Length,
                TranslationProvider.GoogleCloudTranslate, (int)sw.ElapsedMilliseconds,
                Success: false, ErrorMessage: ex.Message);
        }
    }
}
