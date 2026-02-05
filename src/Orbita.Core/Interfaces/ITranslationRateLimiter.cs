using Orbita.Core.Enums;

namespace Orbita.Core.Interfaces;

public interface ITranslationRateLimiter
{
    bool TryAcquire(ulong guildId, PlanTier tier);
}
