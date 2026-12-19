namespace DTS.DDD.RateLimiting;

/// <summary>
/// Marks a static class whose constants are rate limits. Every <c>public const string</c> of the class is one limit,
/// and an attribute derived from <see cref="RateLimitAttribute"/> on the constant gives its limiter and its numbers.
/// <code>
/// [RateLimits]
/// public static class HarborRateLimits
/// {
///     [FixedWindow(Permits = 30, WindowSeconds = 300)]
///     public const string PublicLookup = "public-lookup";
/// }
/// </code>
/// </summary>
/// <remarks>
/// A request names a limit with <see cref="RateLimitedAttribute"/>: <c>[RateLimited(HarborRateLimits.PublicLookup)]</c>.
/// <c>AddRequestRateLimits(typeof(HarborRateLimits))</c> registers the limits of the class. Configuration can change
/// the numbers of one limit under <c>RateLimits:&lt;name&gt;</c>, for example <c>RateLimits:public-lookup:Permits</c>.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RateLimitsAttribute : Attribute;
