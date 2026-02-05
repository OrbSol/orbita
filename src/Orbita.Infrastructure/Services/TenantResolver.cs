using Microsoft.EntityFrameworkCore;
using Orbita.Core.Entities;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;

namespace Orbita.Infrastructure.Services;

public class TenantResolver : ITenantResolver
{
    private readonly OrbitaDbContext _db;

    public TenantResolver(OrbitaDbContext db)
    {
        _db = db;
    }

    public async Task<Tenant?> ResolveByGuildIdAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        return await _db.Tenants
            .Include(t => t.GuildSettings)
                .ThenInclude(gs => gs!.ChannelSettings)
            .Include(t => t.Subscriptions)
                .ThenInclude(s => s.Plan)
                    .ThenInclude(p => p.ModelAllowances)
            .Include(t => t.ModuleSelections)
            .Include(t => t.PlanState)
            .Include(t => t.CreditBalance)
            .FirstOrDefaultAsync(t => t.DiscordGuildId == guildId, cancellationToken);
    }
}
