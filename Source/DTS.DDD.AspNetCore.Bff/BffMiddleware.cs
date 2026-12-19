using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// Runs before <c>UseAuthentication</c>. Refuses a request that fails the CSRF check or the Origin check with 403.
/// Then finds the session of a request that has the session cookie and no <c>Authorization</c> header, and sets
/// <see cref="IBffSessionFeature"/>. <see cref="BffBearerHandoff"/> gives its access token to the bearer scheme.
/// </summary>
internal sealed partial class BffMiddleware(
    RequestDelegate next,
    IOptions<BffOptions> options,
    BffSessions sessions,
    BffCookies cookies,
    BffOrigins origins,
    ILogger<BffMiddleware> logger)
{
    private readonly BffOptions _options = options.Value;

    public async Task InvokeAsync(HttpContext context)
    {
        context.Features.Set(BffPipeline.Instance);

        var request = context.Request;
        var bearer = request.Headers.Authorization.Count > 0;
        var hasCookie = cookies.HasSessionCookie(context);
        var usesCookie = !bearer && hasCookie;

        if (context.WebSockets.IsWebSocketRequest)
        {
            // A browser sends no custom header on a websocket handshake, and a websocket has no CORS. The Origin
            // check replaces the CSRF check here. A handshake that would use the cookie must carry an Origin.
            if (!origins.OriginPasses(request, required: usesCookie))
            {
                LogRefused(logger, "websocket origin", request.Path);
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }
        else if (NeedsCsrf(request, usesCookie) && !origins.PassesCsrf(request, originRequired: NeedsOrigin(request, hasCookie)))
        {
            LogRefused(logger, "csrf", request.Path);
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (usesCookie)
        {
            await sessions.FindAsync(context, context.RequestAborted).ConfigureAwait(false);
        }

        await next(context).ConfigureAwait(false);
    }

    /// <summary>
    /// A request that uses the cookie needs the CSRF header, except a GET or HEAD below <see cref="BffOptions.BasePath"/>.
    /// Every other request below <see cref="BffOptions.BasePath"/> needs it too, also without a cookie, against
    /// login CSRF.
    /// </summary>
    private bool NeedsCsrf(HttpRequest request, bool usesCookie)
    {
        var safe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);
        var belowBasePath = request.Path.StartsWithSegments(_options.BasePath);

        return belowBasePath ? !safe : usesCookie;
    }

    /// <summary>
    /// A request below <see cref="BffOptions.BasePath"/> other than GET or HEAD, without the session cookie, needs an
    /// allowed Origin, against login CSRF. A browser sends Origin on every POST, so only a request that no browser
    /// sent lacks it.
    /// </summary>
    private bool NeedsOrigin(HttpRequest request, bool hasCookie)
        => !hasCookie
            && request.Path.StartsWithSegments(_options.BasePath)
            && !HttpMethods.IsGet(request.Method)
            && !HttpMethods.IsHead(request.Method);

    [LoggerMessage(Level = LogLevel.Information, Message = "The BFF refused a request to {Path}: {Check} check failed.")]
    private static partial void LogRefused(ILogger logger, string check, PathString path);
}

/// <summary>Set by <see cref="BffMiddleware"/>, so an endpoint of <c>MapBff()</c> can tell that <c>UseBff()</c> runs.</summary>
internal sealed class BffPipeline
{
    public static readonly BffPipeline Instance = new();
}
