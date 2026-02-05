using Orbita.Core.Enums;

namespace Orbita.Web.Models;

public class ModuleSelectionViewModel
{
    public PlanTier CurrentBotTier { get; set; }
    public int MaxModules { get; set; }
    public List<FeatureModule> SelectedModules { get; set; } = [];
    public List<FeatureModule> AvailableModules { get; set; } = [];
    public bool IsProTier { get; set; }
}
