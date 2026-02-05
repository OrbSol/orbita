using Orbita.Core.Enums;

namespace Orbita.Core.Entities;

public class TenantModuleSelection
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public FeatureModule Module { get; set; }
    public DateTime ActivatedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
