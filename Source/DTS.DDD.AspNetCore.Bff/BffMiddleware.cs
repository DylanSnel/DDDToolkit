using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// Runs before <c>UseAuthentication</c>. Refuses a request that fails the CSRF check or the Origin check with 403.
/// Then finds the session of a request that has the session cookie and no <c>Authorization</c> header, and sets
/// <see cref="IBffSessionFeature"/>. <see cref="BffBearerHandoff"/> gives its access token to the bearer scheme. A
/// request to a path of the API whose cookie names no session gets 401 with <c>{ "code": "session_not_found" }</c>.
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

        if (usesCookie
            && await sessions.FindAsync(context, context.RequestAborted).ConfigureAwait(false) is null
            && IsApiPath(request.Path))
        {
            // BffSessions expired the cookie when the session is gone, ended or refused, or the cookie does not decrypt.
            LogNoSession(logger, request.Path);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.WriteAsJsonAsync(new BffNoSession(NoSessionCode), context.RequestAborted).ConfigureAwait(false);
            return;
        }

        await next(context).ConfigureAwait(false);
    }

    /// <summary>The code in the body of the 401 for a cookie that names no session.</summary>
    internal const string NoSessionCode = "session_not_found";

    /// <summary>
    /// Whether <paramref name="path"/> is below one of <see cref="BffOptions.ApiPaths"/>, or outside
    /// <see cref="BffOptions.BasePath"/> when the list is empty.
    /// </summary>
    private bool IsApiPath(PathString path)
        => _options.ApiPaths.Count == 0
            ? !path.StartsWithSegments(_options.BasePath)
            : _options.ApiPaths.Any(api => path.StartsWithSegments(api));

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

    [LoggerMessage(Level = LogLevel.Information, Message = "The BFF answered 401 to a request to {Path}: the session cookie names no session.")]
    private static partial void LogNoSession(ILogger logger, PathString path);

    [LoggerMessage(Level = LogLevel.Information, Message = "The BFF refused a request to {Path}: {Check} check failed.")]
    private static partial void LogRefused(ILogger logger, string check, PathString path);
}

/// <summary>The body of the 401 that <see cref="BffMiddleware"/> writes for a cookie that names no session.</summary>
internal sealed record BffNoSession(string Code);

/// <summary>Set by <see cref="BffMiddleware"/>, so an endpoint of <c>MapBff()</c> can tell that <c>UseBff()</c> runs.</summary>
internal sealed class BffPipeline
{
    public static readonly BffPipeline Instance = new();
}
