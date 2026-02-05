namespace Orbita.Core.Discord;

public static class FlagLanguageMap
{
    private static readonly Dictionary<string, string> FlagToLanguage = new()
    {
        { "\U0001F1E6\U0001F1EA", "ar" }, // 🇦🇪 United Arab Emirates → Arabic
        { "\U0001F1E7\U0001F1EC", "bg" }, // 🇧🇬 Bulgaria → Bulgarian
        { "\U0001F1E7\U0001F1F7", "pt" }, // 🇧🇷 Brazil → Portuguese
        { "\U0001F1E8\U0001F1E6", "en" }, // 🇨🇦 Canada → English
        { "\U0001F1E8\U0001F1ED", "de" }, // 🇨🇭 Switzerland → German
        { "\U0001F1E8\U0001F1F3", "zh" }, // 🇨🇳 China → Chinese
        { "\U0001F1E8\U0001F1FF", "cs" }, // 🇨🇿 Czech Republic → Czech
        { "\U0001F1E9\U0001F1EA", "de" }, // 🇩🇪 Germany → German
        { "\U0001F1E9\U0001F1F0", "da" }, // 🇩🇰 Denmark → Danish
        { "\U0001F1EA\U0001F1F8", "es" }, // 🇪🇸 Spain → Spanish
        { "\U0001F1EA\U0001F1EA", "et" }, // 🇪🇪 Estonia → Estonian
        { "\U0001F1EA\U0001F1EC", "ar" }, // 🇪🇬 Egypt → Arabic
        { "\U0001F1EB\U0001F1EE", "fi" }, // 🇫🇮 Finland → Finnish
        { "\U0001F1EB\U0001F1F7", "fr" }, // 🇫🇷 France → French
        { "\U0001F1EC\U0001F1E7", "en" }, // 🇬🇧 United Kingdom → English
        { "\U0001F1EC\U0001F1F7", "el" }, // 🇬🇷 Greece → Greek
        { "\U0001F1ED\U0001F1F0", "zh" }, // 🇭🇰 Hong Kong → Chinese
        { "\U0001F1ED\U0001F1F7", "hr" }, // 🇭🇷 Croatia → Croatian
        { "\U0001F1ED\U0001F1FA", "hu" }, // 🇭🇺 Hungary → Hungarian
        { "\U0001F1EE\U0001F1E9", "id" }, // 🇮🇩 Indonesia → Indonesian
        { "\U0001F1EE\U0001F1EA", "ga" }, // 🇮🇪 Ireland → Irish
        { "\U0001F1EE\U0001F1F1", "he" }, // 🇮🇱 Israel → Hebrew
        { "\U0001F1EE\U0001F1F3", "hi" }, // 🇮🇳 India → Hindi
        { "\U0001F1EE\U0001F1F9", "it" }, // 🇮🇹 Italy → Italian
        { "\U0001F1EF\U0001F1F5", "ja" }, // 🇯🇵 Japan → Japanese
        { "\U0001F1F0\U0001F1F7", "ko" }, // 🇰🇷 South Korea → Korean
        { "\U0001F1F1\U0001F1F9", "lt" }, // 🇱🇹 Lithuania → Lithuanian
        { "\U0001F1F1\U0001F1FB", "lv" }, // 🇱🇻 Latvia → Latvian
        { "\U0001F1F2\U0001F1FD", "es" }, // 🇲🇽 Mexico → Spanish
        { "\U0001F1F2\U0001F1FE", "ms" }, // 🇲🇾 Malaysia → Malay
        { "\U0001F1F3\U0001F1F1", "nl" }, // 🇳🇱 Netherlands → Dutch
        { "\U0001F1F3\U0001F1F4", "nb" }, // 🇳🇴 Norway → Norwegian Bokmål
        { "\U0001F1F5\U0001F1ED", "fil" }, // 🇵🇭 Philippines → Filipino
        { "\U0001F1F5\U0001F1F0", "ur" }, // 🇵🇰 Pakistan → Urdu
        { "\U0001F1F5\U0001F1F1", "pl" }, // 🇵🇱 Poland → Polish
        { "\U0001F1F5\U0001F1F9", "pt" }, // 🇵🇹 Portugal → Portuguese
        { "\U0001F1F7\U0001F1F4", "ro" }, // 🇷🇴 Romania → Romanian
        { "\U0001F1F7\U0001F1FA", "ru" }, // 🇷🇺 Russia → Russian
        { "\U0001F1F8\U0001F1E6", "ar" }, // 🇸🇦 Saudi Arabia → Arabic
        { "\U0001F1F8\U0001F1EA", "sv" }, // 🇸🇪 Sweden → Swedish
        { "\U0001F1F8\U0001F1EE", "sl" }, // 🇸🇮 Slovenia → Slovenian
        { "\U0001F1F8\U0001F1F0", "sk" }, // 🇸🇰 Slovakia → Slovak
        { "\U0001F1F9\U0001F1ED", "th" }, // 🇹🇭 Thailand → Thai
        { "\U0001F1F9\U0001F1F7", "tr" }, // 🇹🇷 Turkey → Turkish
        { "\U0001F1F9\U0001F1FC", "zh" }, // 🇹🇼 Taiwan → Chinese
        { "\U0001F1FA\U0001F1E6", "uk" }, // 🇺🇦 Ukraine → Ukrainian
        { "\U0001F1FA\U0001F1F8", "en" }, // 🇺🇸 United States → English
        { "\U0001F1FB\U0001F1F3", "vi" }, // 🇻🇳 Vietnam → Vietnamese
    };

    public static bool TryGetLanguage(string emoji, out string languageCode)
    {
        return FlagToLanguage.TryGetValue(emoji, out languageCode!);
    }
}
