using System.Collections.Concurrent;
using System.Threading.RateLimiting;

namespace DTS.DDD.RateLimiting;

/// <summary>
/// The counters of the limits of the catalogue, one <see cref="PartitionedRateLimiter{TResource}"/> per limit. It is a
/// singleton, so the counters hold across requests. The counters live in the memory of one process. Each replica of
/// a host counts on its own.
/// </summary>
/// <param name="catalogue">The limits.</param>
public sealed class RequestRateLimiter(RateLimitCatalogue catalogue) : IDisposable
{
    private readonly ConcurrentDictionary<string, PartitionedRateLimiter<CallerPartition>> _limiters = new(StringComparer.Ordinal);

    /// <summary>The limits.</summary>
    public RateLimitCatalogue Catalogue { get; } = catalogue;

    /// <summary>
    /// Takes one permit of <paramref name="limit"/> for <paramref name="partition"/>. The answer is null when the
    /// partition got the permit, and otherwise the time after which the partition gets one again.
    /// </summary>
    /// <exception cref="InvalidOperationException">The catalogue has no limit named <paramref name="limit"/>.</exception>
    public TimeSpan? TryAcquire(string limit, CallerPartition partition)
    {
        var limiter = _limiters.GetOrAdd(limit, static (name, catalogue) => Create(catalogue[name]), Catalogue);
        using var lease = limiter.AttemptAcquire(partition);
        if (lease.IsAcquired)
        {
            return null;
        }

        return lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ? retryAfter : TimeSpan.FromSeconds(1);
    }

    // One limiter per partition of the limit.
    private static PartitionedRateLimiter<CallerPartition> Create(RateLimit limit)
    {
        ArgumentNullException.ThrowIfNull(limit);
        return PartitionedRateLimiter.Create<CallerPartition, CallerPartition>(partition =>
            RateLimitPartition.Get(partition, key => limit.CreateLimiter(key.Trusted)));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var limiter in _limiters.Values)
        {
            limiter.Dispose();
        }
    }
}
