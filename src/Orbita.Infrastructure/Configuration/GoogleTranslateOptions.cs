namespace Orbita.Infrastructure.Configuration;

public class GoogleTranslateOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = "https://translation.googleapis.com/language/translate/v2";
}
