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

public class AzureTranslationProvider : ITranslationProvider
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AzureTranslatorOptions _options;
    private readonly ILogger<AzureTranslationProvider> _logger;

    public AzureTranslationProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<AzureTranslatorOptions> options,
        ILogger<AzureTranslationProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public TranslationProvider ProviderType => TranslationProvider.AzureTranslator;

    public async Task<TranslationResult> TranslateAsync(
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            var client = _httpClientFactory.CreateClient("AzureTranslator");

            var url = $"{_options.Endpoint}/translate?api-version=3.0&to={targetLanguage}";
            if (!string.IsNullOrEmpty(sourceLanguage))
                url += $"&from={sourceLanguage}";

            var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("Ocp-Apim-Subscription-Key", _options.SubscriptionKey);
            request.Headers.Add("Ocp-Apim-Subscription-Region", _options.Region);

            var body = JsonSerializer.Serialize(new[] { new { Text = text } });
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");

            var response = await client.SendAsync(request, cancellationToken);
            sw.Stop();

            if ((int)response.StatusCode == 429)
            {
                _logger.LogWarning("Azure Translator rate limited (429)");
                return new TranslationResult(
                    string.Empty, string.Empty, text.Length,
                    TranslationProvider.AzureTranslator, (int)sw.ElapsedMilliseconds,
                    Success: false, ErrorMessage: "Rate limited by Azure Translator");
            }

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Azure Translator returned {StatusCode}: {Body}", response.StatusCode, errorBody);
                return new TranslationResult(
                    string.Empty, string.Empty, text.Length,
                    TranslationProvider.AzureTranslator, (int)sw.ElapsedMilliseconds,
                    Success: false, ErrorMessage: $"Azure Translator error: {response.StatusCode}");
            }

            var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            var firstResult = json.EnumerateArray().First();
            var translatedText = firstResult.GetProperty("translations")[0].GetProperty("text").GetString()!;
            var detectedLanguage = sourceLanguage ?? string.Empty;

            if (firstResult.TryGetProperty("detectedLanguage", out var detected))
                detectedLanguage = detected.GetProperty("language").GetString() ?? string.Empty;

            _logger.LogDebug("Azure translated {CharCount} chars in {LatencyMs}ms", text.Length, sw.ElapsedMilliseconds);

            return new TranslationResult(
                translatedText, detectedLanguage, text.Length,
                TranslationProvider.AzureTranslator, (int)sw.ElapsedMilliseconds,
                Success: true);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "Azure Translator exception");
            return new TranslationResult(
                string.Empty, string.Empty, text.Length,
                TranslationProvider.AzureTranslator, (int)sw.ElapsedMilliseconds,
                Success: false, ErrorMessage: ex.Message);
        }
    }
}
