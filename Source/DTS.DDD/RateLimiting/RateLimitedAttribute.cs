namespace DTS.DDD.RateLimiting;

/// <summary>
/// Puts a request under a rate limit of the application. The argument is a constant of a class marked
/// <see cref="RateLimitsAttribute"/>.
/// <code>
/// [AllowAnonymous]
/// [RateLimited(HarborRateLimits.PublicLookup)]
/// public sealed record GetLoginPolicyQuery(string Email) : IResultQuery&lt;LoginPolicy?&gt;;
/// </code>
/// </summary>
/// <remarks>
/// <see cref="RateLimitBehavior{TMessage, TResponse}"/> takes one permit for each request that the mediator sends. A
/// GraphQL document with five aliases of one field sends five requests and takes five permits. A signed-in caller
/// counts per user id, and a caller without a sign-in counts per IP address. A caller without a permit gets the
/// refusal <c>Access.RateLimited</c>. System work takes no permit. DDD00129 reports an argument that is no constant of
/// a class marked <see cref="RateLimitsAttribute"/>.
/// </remarks>
/// <param name="limit">The name of the limit, such as <c>HarborRateLimits.PublicLookup</c>.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class RateLimitedAttribute(string limit) : Attribute
{
    /// <summary>The name of the limit.</summary>
    public string Limit { get; } = limit;
}
