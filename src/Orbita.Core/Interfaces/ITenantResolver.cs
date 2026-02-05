using Orbita.Core.Entities;

namespace Orbita.Core.Interfaces;

public interface ITenantResolver
{
    Task<Tenant?> ResolveByGuildIdAsync(ulong guildId, CancellationToken cancellationToken = default);
}
