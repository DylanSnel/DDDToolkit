using System.Globalization;
using System.Threading.RateLimiting;

namespace DTS.DDD.RateLimiting;

/// <summary>The limiters that a <see cref="RateLimit"/> can have.</summary>
public enum RateLimitKind
{
    /// <summary><see cref="FixedWindowRateLimiter"/>.</summary>
    FixedWindow,

    /// <summary><see cref="SlidingWindowRateLimiter"/>.</summary>
    SlidingWindow,

    /// <summary><see cref="TokenBucketRateLimiter"/>.</summary>
    TokenBucket,
}

/// <summary>
/// One rate limit of the catalogue: its name, its limiter and its numbers, after configuration changed them.
/// </summary>
/// <param name="Name">The name, the value of the constant, such as <c>public-lookup</c>.</param>
/// <param name="Kind">The limiter.</param>
/// <param name="Permits">How many requests one caller may send in <paramref name="Period"/>.</param>
/// <param name="TrustedPermits">How many requests a caller from a trusted network may send in <paramref name="Period"/>.</param>
/// <param name="Period">The window of a fixed or sliding window, or the period of <paramref name="Permits"/> of a token bucket.</param>
/// <param name="Segments">The segments of a sliding window. 0 for the other limiters.</param>
/// <param name="Burst">The size of a token bucket. 0 for the other limiters.</param>
public sealed record RateLimit(string Name, RateLimitKind Kind, int Permits, int TrustedPermits, TimeSpan Period, int Segments, int Burst)
{
    /// <summary>A new limiter of this limit for one partition.</summary>
    /// <param name="trusted">Whether the partition is a caller from a trusted network.</param>
    public RateLimiter CreateLimiter(bool trusted)
    {
        var permits = trusted ? TrustedPermits : Permits;
        return Kind switch
        {
            RateLimitKind.FixedWindow => new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = Period,
                QueueLimit = 0,
            }),
            RateLimitKind.SlidingWindow => new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = Period,
                SegmentsPerWindow = Segments,
                QueueLimit = 0,
            }),
            _ => new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
            {
                TokenLimit = trusted ? Math.Max(1, (int)((long)Burst * TrustedPermits / Permits)) : Burst,
                TokensPerPeriod = 1,
                ReplenishmentPeriod = Period / permits,
                QueueLimit = 0,
            }),
        };
    }

    /// <summary>The limit of a constant marked with <paramref name="attribute"/>.</summary>
    internal static RateLimit From(string name, RateLimitAttribute attribute)
    {
        var (kind, seconds, segments, burst) = attribute switch
        {
            FixedWindowAttribute fixedWindow => (RateLimitKind.FixedWindow, fixedWindow.WindowSeconds, 0, 0),
            SlidingWindowAttribute sliding => (RateLimitKind.SlidingWindow, sliding.WindowSeconds, sliding.Segments, 0),
            TokenBucketAttribute bucket => (RateLimitKind.TokenBucket, bucket.PerSeconds, 0, bucket.Burst),
            _ => throw new InvalidOperationException($"Rate limit '{name}' has the attribute {attribute.GetType().Name}, which the toolkit does not know."),
        };

        return new RateLimit(name, kind, attribute.Permits, attribute.TrustedPermits, TimeSpan.FromSeconds(seconds), segments, burst);
    }

    /// <summary>
    /// This limit with the numbers that <paramref name="read"/> returns for the keys <c>Permits</c>,
    /// <c>TrustedPermits</c>, <c>WindowSeconds</c>, <c>PerSeconds</c>, <c>Segments</c> and <c>Burst</c>, and then checked.
    /// </summary>
    /// <exception cref="InvalidOperationException">A number is not a whole number, or a number is out of range.</exception>
    internal RateLimit Configured(Func<string, string?> read)
    {
        var configured = this with
        {
            Permits = Number(read, "Permits") ?? Permits,
            TrustedPermits = Number(read, "TrustedPermits") ?? TrustedPermits,
            Period = Number(read, Kind == RateLimitKind.TokenBucket ? "PerSeconds" : "WindowSeconds") is { } seconds ? TimeSpan.FromSeconds(seconds) : Period,
            Segments = Kind == RateLimitKind.SlidingWindow ? Number(read, "Segments") ?? Segments : Segments,
            Burst = Kind == RateLimitKind.TokenBucket ? Number(read, "Burst") ?? Burst : Burst,
        };

        if (configured.TrustedPermits == 0)
        {
            configured = configured with { TrustedPermits = configured.Permits };
        }

        configured.Check();
        return configured;
    }

    private void Check()
    {
        if (Permits <= 0 || TrustedPermits < Permits || Period <= TimeSpan.Zero
            || (Kind == RateLimitKind.SlidingWindow && Segments <= 0)
            || (Kind == RateLimitKind.TokenBucket && Burst <= 0))
        {
            throw new InvalidOperationException(
                $"Rate limit '{Name}' has numbers that no limiter takes: Permits {Permits}, TrustedPermits {TrustedPermits}, " +
                $"period {Period.TotalSeconds.ToString(CultureInfo.InvariantCulture)} seconds, Segments {Segments}, Burst {Burst}. " +
                "Permits, the period, and the Segments of a sliding window or the Burst of a token bucket are above 0. TrustedPermits is 0 or at least Permits.");
        }
    }

    private int? Number(Func<string, string?> read, string key)
        => read(key) is not { } text
            ? null
            : int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
                ? number
                : throw new InvalidOperationException($"RateLimits:{Name}:{key} is '{text}', which is no whole number.");
}
