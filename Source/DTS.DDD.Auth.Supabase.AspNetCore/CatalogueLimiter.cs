using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using DTS.DDD.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DTS.DDD.Auth.Supabase.AspNetCore;

/// <summary>
/// Sets the global limiter of the ASP.NET Core rate limiter (<c>AddRateLimiter</c>) from two limits of the
/// <see cref="RateLimitCatalogue"/>, so every HTTP request counts.
/// </summary>
public static class CatalogueLimiter
{
    /// <summary>
    /// Counts each HTTP request under <paramref name="anonymous"/> per IP address (an IPv6 address per /64 block) for a
    /// caller without a token, and under <paramref name="signedIn"/> per <c>sub</c> claim for a signed-in caller. A
    /// caller from a trusted network (<see cref="ITrustedNetworks"/>) gets the <c>TrustedPermits</c> of
    /// <paramref name="anonymous"/>. A caller over the limit gets status 429 with <c>Retry-After</c>, and the limiter
    /// writes a warning with the partition kind and without the address. An endpoint with <c>DisableRateLimiting()</c>,
    /// such as a health check, takes no permit.
    /// <code>
    /// builder.Services.AddRequestRateLimits(typeof(HarborRateLimits));
    /// builder.Services.AddRateLimiter(options =&gt; options.UseCatalogueLimiter(
    ///     anonymous: HarborRateLimits.AnonymousHttp,
    ///     signedIn: HarborRateLimits.SignedInHttp));
    /// ...
    /// app.UseAuthentication();
    /// app.UseRateLimiter();
    /// </code>
    /// </summary>
    /// <remarks>
    /// <c>app.UseRateLimiter()</c> runs after <c>UseAuthentication()</c>, so the limiter sees the <c>sub</c> claim.
    /// <c>AddRequestRateLimits</c> registers the catalogue that this limiter reads.
    /// </remarks>
    /// <param name="options">The options of the ASP.NET Core rate limiter.</param>
    /// <param name="anonymous">The limit of a caller without a token.</param>
    /// <param name="signedIn">The limit of a signed-in caller.</param>
    public static RateLimiterOptions UseCatalogueLimiter(this RateLimiterOptions options, string anonymous, string signedIn)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrEmpty(anonymous);
        ArgumentException.ThrowIfNullOrEmpty(signedIn);

        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            PartitionOf(context, context.User.FindFirstValue("sub") is { Length: > 0 } ? signedIn : anonymous));

        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = static (rejected, _) =>
        {
            var context = rejected.HttpContext;
            if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            {
                context.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            }

            var kind = context.User.FindFirstValue("sub") is null ? "IP address" : "user";
            context.RequestServices.GetService<ILoggerFactory>()?
                .CreateLogger(typeof(CatalogueLimiter).FullName!)
                .LogWarning("The rate limiter refused {Method} {Route} of a caller counted per {Partition}.", context.Request.Method, RouteOf(context), kind);
            return ValueTask.CompletedTask;
        };

        return options;
    }

    /// <summary>
    /// The route template of the endpoint that ASP.NET Core matched, such as <c>/unsubscribe/{token}</c>, or
    /// <c>(no endpoint)</c>. The log gets the template, because the path can hold a token.
    /// </summary>
    private static string RouteOf(HttpContext context)
        => context.GetEndpoint() is RouteEndpoint { RoutePattern.RawText: { } template }
            ? template.StartsWith('/') ? template : "/" + template
            : "(no endpoint)";

    /// <summary>
    /// Adds the limit <paramref name="limit"/> of the catalogue as a named policy of the ASP.NET Core rate limiter, for
    /// endpoints that need a limit of their own on top of the global limiter, such as sign-in. The policy has the name
    /// of the limit. A signed-in caller counts per <c>sub</c> claim, and a caller without a token per IP address. A
    /// caller from a trusted network gets the <c>TrustedPermits</c> of the limit.
    /// <code>
    /// builder.Services.AddRateLimiter(options =&gt; options
    ///     .UseCatalogueLimiter(HarborRateLimits.AnonymousHttp, HarborRateLimits.SignedInHttp)
    ///     .AddCatalogueLimit(HarborRateLimits.SignIn));
    /// ...
    /// app.MapSupabaseBff(signInLimit: HarborRateLimits.SignIn);
    /// </code>
    /// </summary>
    /// <param name="options">The options of the ASP.NET Core rate limiter.</param>
    /// <param name="limit">The limit, which is also the name of the policy.</param>
    public static RateLimiterOptions AddCatalogueLimit(this RateLimiterOptions options, string limit)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrEmpty(limit);

        options.AddPolicy(limit, context => PartitionOf(context, limit));
        return options;
    }

    // The counter of the caller under one limit. The key holds the limit, so two limits never share a counter.
    private static RateLimitPartition<string> PartitionOf(HttpContext context, string name)
    {
        var limit = context.RequestServices.GetRequiredService<RateLimitCatalogue>()[name];
        var caller = context.User.FindFirstValue("sub") is { Length: > 0 } user
            ? CallerPartition.OfUser(user)
            : CallerPartition.OfAddress(context.Connection.RemoteIpAddress, context.RequestServices.GetService<ITrustedNetworks>());
        return RateLimitPartition.Get(name + "|" + caller.Key, _ => limit.CreateLimiter(caller.Trusted));
    }
}
