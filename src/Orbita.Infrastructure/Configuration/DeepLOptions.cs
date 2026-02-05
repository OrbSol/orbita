namespace Orbita.Infrastructure.Configuration;

public class DeepLOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public bool UseFreeApi { get; set; } = true;

    public string Endpoint => UseFreeApi
        ? "https://api-free.deepl.com/v2/translate"
        : "https://api.deepl.com/v2/translate";
}
