namespace DTS.DDD.RateLimiting;

/// <summary>
/// The limiter and the numbers of one rate limit, on a constant of a class marked <see cref="RateLimitsAttribute"/>.
/// The derived attributes are <see cref="FixedWindowAttribute"/>, <see cref="SlidingWindowAttribute"/> and
/// <see cref="TokenBucketAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public abstract class RateLimitAttribute : Attribute
{
    /// <summary>How many requests one caller may send in the period of the limiter.</summary>
    public int Permits { get; set; }

    /// <summary>
    /// How many requests a caller from a trusted network may send in the same period. <see cref="ITrustedNetworks"/>
    /// says which networks are trusted. Default 0: the caller gets <see cref="Permits"/>.
    /// </summary>
    public int TrustedPermits { get; set; }
}

/// <summary>
/// A fixed window: at most <see cref="RateLimitAttribute.Permits"/> requests per window of
/// <see cref="WindowSeconds"/> seconds. The count starts at zero at the start of each window.
/// </summary>
public sealed class FixedWindowAttribute : RateLimitAttribute
{
    /// <summary>The length of one window in seconds.</summary>
    public int WindowSeconds { get; set; }
}

/// <summary>
/// A sliding window: at most <see cref="RateLimitAttribute.Permits"/> requests in any window of
/// <see cref="WindowSeconds"/> seconds. The window moves in <see cref="Segments"/> steps.
/// </summary>
public sealed class SlidingWindowAttribute : RateLimitAttribute
{
    /// <summary>The length of the window in seconds.</summary>
    public int WindowSeconds { get; set; }

    /// <summary>The number of segments of the window. Default 6.</summary>
    public int Segments { get; set; } = 6;
}

/// <summary>
/// A token bucket: <see cref="RateLimitAttribute.Permits"/> requests per <see cref="PerSeconds"/> seconds on
/// average, and at most <see cref="Burst"/> requests at once. The bucket gets one token back every
/// <see cref="PerSeconds"/> / <see cref="RateLimitAttribute.Permits"/> seconds.
/// </summary>
/// <example><c>[TokenBucket(Permits = 120, PerSeconds = 60, Burst = 30)]</c> gives one token every half second.</example>
public sealed class TokenBucketAttribute : RateLimitAttribute
{
    /// <summary>The period of <see cref="RateLimitAttribute.Permits"/> in seconds.</summary>
    public int PerSeconds { get; set; }

    /// <summary>
    /// How many tokens the bucket holds. A caller from a trusted network gets a bucket that is larger in the ratio
    /// of <see cref="RateLimitAttribute.TrustedPermits"/> to <see cref="RateLimitAttribute.Permits"/>.
    /// </summary>
    public int Burst { get; set; }
}
