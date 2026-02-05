using System.Collections.Concurrent;
using Orbita.Core.Enums;
using Orbita.Core.Interfaces;

namespace Orbita.Infrastructure.Services;

public class TranslationRateLimiter : ITranslationRateLimiter
{
    private readonly ConcurrentDictionary<ulong, SlidingWindowCounter> _counters = new();

    public bool TryAcquire(ulong guildId, PlanTier tier)
    {
        var maxPerMinute = tier switch
        {
            PlanTier.Free => 30,
            PlanTier.Basic => 60,
            PlanTier.Pro => 120,
            PlanTier.Elite => 300,
            _ => 30
        };

        var counter = _counters.GetOrAdd(guildId, _ => new SlidingWindowCounter());
        return counter.TryAcquire(maxPerMinute);
    }

    private class SlidingWindowCounter
    {
        private readonly object _lock = new();
        private readonly Queue<DateTime> _timestamps = new();

        public bool TryAcquire(int maxPerMinute)
        {
            lock (_lock)
            {
                var now = DateTime.UtcNow;
                var windowStart = now.AddMinutes(-1);

                while (_timestamps.Count > 0 && _timestamps.Peek() < windowStart)
                    _timestamps.Dequeue();

                if (_timestamps.Count >= maxPerMinute)
                    return false;

                _timestamps.Enqueue(now);
                return true;
            }
        }
    }
}
