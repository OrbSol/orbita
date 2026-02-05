namespace Orbita.Infrastructure.Configuration;

public class AzureTranslatorOptions
{
    public string SubscriptionKey { get; set; } = string.Empty;
    public string Region { get; set; } = "eastus";
    public string Endpoint { get; set; } = "https://api.cognitive.microsofttranslator.com";
}
