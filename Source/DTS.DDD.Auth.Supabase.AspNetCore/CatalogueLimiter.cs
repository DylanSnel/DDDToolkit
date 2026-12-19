using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using DTS.DDD.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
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
        {
            var catalogue = context.RequestServices.GetRequiredService<RateLimitCatalogue>();
            if (context.User.FindFirstValue("sub") is { Length: > 0 } user)
            {
                var userLimit = catalogue[signedIn];
                return RateLimitPartition.Get(CallerPartition.OfUser(user).Key, _ => userLimit.CreateLimiter(trusted: false));
            }

            var caller = CallerPartition.OfAddress(context.Connection.RemoteIpAddress, context.RequestServices.GetService<ITrustedNetworks>());
            var limit = catalogue[anonymous];
            return RateLimitPartition.Get(caller.Key, _ => limit.CreateLimiter(caller.Trusted));
        });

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
                .LogWarning("The rate limiter refused {Method} {Path} of a caller counted per {Partition}.", context.Request.Method, context.Request.Path, kind);
            return ValueTask.CompletedTask;
        };

        return options;
    }
}
