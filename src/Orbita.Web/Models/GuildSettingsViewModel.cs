using Orbita.Core.Enums;

namespace Orbita.Web.Models;

public class GuildSettingsViewModel
{
    public string GuildName { get; set; } = string.Empty;
    public bool TranslationEnabled { get; set; }
    public string DefaultLanguageCode { get; set; } = "en";
    public TranslationProvider PreferredProvider { get; set; }
    public bool UseThreadReplies { get; set; }
    public bool UseEmbedMode { get; set; }
    public bool ReactionRolesEnabled { get; set; }
    public List<ChannelSettingViewModel> ExcludedChannels { get; set; } = [];
    public ulong? NewExcludedChannelId { get; set; }
}
