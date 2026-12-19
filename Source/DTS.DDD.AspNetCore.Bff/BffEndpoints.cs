using System.Text.Json;
using DTS.DDD.Abstractions.Attributes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>The handlers of the endpoints that <c>MapBff()</c> maps.</summary>
internal static partial class BffEndpoints
{
    /// <summary>
    /// <c>GET {BasePath}/session</c>: whether the request has a session, the user id, the end of the session, and the
    /// claims <c>email</c> and <c>amr</c> of the access token. Never a token.
    /// </summary>
    public static async Task<IResult> SessionAsync(HttpContext context)
    {
        var sessions = Services(context).GetRequiredService<BffSessions>();
        var session = await sessions.FindAsync(context, context.RequestAborted).ConfigureAwait(false);

        context.Response.Headers.CacheControl = "no-store";
        if (session is null)
        {
            return Results.Json(new BffSessionState(false, null, null, null, null));
        }

        var (email, methods) = BffTokenClaims.Of(session.AccessToken);
        return Results.Json(new BffSessionState(true, session.UserId, session.EndsAt, email, methods));
    }

    /// <summary>
    /// <c>POST {BasePath}/sign-out</c>: ends the session. The scope comes from the query (<c>?scope=everywhere</c>),
    /// a form field or a JSON body (<c>{"scope":"everywhere"}</c>). The values are <c>this</c> (default) and <c>everywhere</c>.
    /// </summary>
    public static async Task<IResult> SignOutAsync(HttpContext context)
    {
        var services = Services(context);
        if (await ScopeOfAsync(context.Request).ConfigureAwait(false) is not { } scope)
        {
            return Results.BadRequest();
        }

        await services.GetRequiredService<IBffSignIn>().SignOutAsync(context, scope, context.RequestAborted).ConfigureAwait(false);
        return Results.NoContent();
    }

    /// <summary>
    /// <c>GET {BasePath}/sign-in?connection=&amp;login_hint=&amp;prompt=&amp;return=</c>: starts the code flow with PKCE.
    /// Keeps the verifier, the state and the return path in an encrypted cookie for <c>{BasePath}/callback</c>, and
    /// redirects to the authorization endpoint of the provider.
    /// </summary>
    public static IResult SignIn(HttpContext context)
    {
        var services = Services(context);
        var options = services.GetRequiredService<IOptions<BffOptions>>().Value;
        var query = context.Request.Query;

        var verifier = BffRandom.NewValue();
        var state = BffRandom.NewValue();
        var request = context.Request;
        var redirectUri = new Uri($"{request.Scheme}://{request.Host.Value}{request.PathBase.Add(options.BasePath).Add("/callback")}");

        services.GetRequiredService<BffCookies>().WriteSignIn(context, new BffPendingSignIn(state, verifier, BffReturnPath.Clean(query["return"]), redirectUri));

        var authorization = new BffAuthorization(
            redirectUri,
            BffRandom.ChallengeOf(verifier),
            state,
            Connection: NullIfEmpty(query["connection"]),
            LoginHint: NullIfEmpty(query["login_hint"]),
            Prompt: NullIfEmpty(query["prompt"]));

        return Results.Redirect(services.GetRequiredService<IBffTokenProvider>().CreateAuthorizationUri(authorization).AbsoluteUri);
    }

    /// <summary>
    /// <c>GET {BasePath}/callback?code=&amp;state=</c>: checks the state, trades the code for tokens, starts the session
    /// and redirects to the return path. A failure redirects to the return path with <c>?sign_in_error=</c> and one
    /// of the codes of <see cref="BffSignInErrors"/>.
    /// </summary>
    public static async Task<IResult> CallbackAsync(HttpContext context)
    {
        var services = Services(context);
        var cookies = services.GetRequiredService<BffCookies>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(BffEndpoints));
        var query = context.Request.Query;

        var pending = cookies.ReadSignIn(context);
        cookies.ExpireSignIn(context);

        var returnPath = pending?.ReturnPath ?? "/";
        if (pending is null || !BffRandom.SameValue(query["state"].ToString(), pending.State))
        {
            LogSignInFailed(logger, BffSignInErrors.InvalidState);
            return Results.Redirect(QueryHelpers.AddQueryString(returnPath, "sign_in_error", BffSignInErrors.InvalidState));
        }

        if (!string.IsNullOrEmpty(query["error"]) || NullIfEmpty(query["code"]) is not { } code)
        {
            LogSignInFailed(logger, BffSignInErrors.ProviderError);
            return Results.Redirect(QueryHelpers.AddQueryString(returnPath, "sign_in_error", BffSignInErrors.ProviderError));
        }

        var error = await SignInAsync(context, services, code, pending, logger).ConfigureAwait(false);
        return Results.Redirect(error is null ? returnPath : QueryHelpers.AddQueryString(returnPath, "sign_in_error", error));
    }

    private static async Task<string?> SignInAsync(HttpContext context, IServiceProvider services, string code, BffPendingSignIn pending, ILogger logger)
    {
        BffTokens tokens;
        try
        {
            tokens = await services.GetRequiredService<IBffTokenProvider>()
                .ExchangeCodeAsync(code, pending.CodeVerifier, pending.RedirectUri, context.RequestAborted).ConfigureAwait(false);
        }
        catch (BffTokenRefusedException)
        {
            LogSignInFailed(logger, BffSignInErrors.CodeRefused);
            return BffSignInErrors.CodeRefused;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogProviderFailed(logger, exception.GetType().Name);
            return BffSignInErrors.ProviderUnavailable;
        }

        try
        {
            await services.GetRequiredService<IBffSignIn>().SignInAsync(context, tokens, context.RequestAborted).ConfigureAwait(false);
            return null;
        }
        catch (BffTokenRefusedException)
        {
            LogSignInFailed(logger, BffSignInErrors.TokenRefused);
            return BffSignInErrors.TokenRefused;
        }
    }

    private static async Task<BffSignOutScope?> ScopeOfAsync(HttpRequest request)
    {
        string? scope = request.Query["scope"];

        if (scope is null && request.HasFormContentType)
        {
            scope = (await request.ReadFormAsync(request.HttpContext.RequestAborted).ConfigureAwait(false))["scope"];
        }
        else if (scope is null && request.HasJsonContentType())
        {
            try
            {
                using var body = await JsonDocument.ParseAsync(request.Body, cancellationToken: request.HttpContext.RequestAborted).ConfigureAwait(false);
                if (body.RootElement.ValueKind == JsonValueKind.Object && body.RootElement.TryGetProperty("scope", out var value))
                {
                    scope = value.ValueKind == JsonValueKind.String ? value.GetString() : string.Empty;
                }
            }
            catch (JsonException)
            {
                return null;
            }
        }

        return scope?.ToLowerInvariant() switch
        {
            null or "this" => BffSignOutScope.ThisSession,
            "everywhere" => BffSignOutScope.Everywhere,
            _ => null,
        };
    }

    private static IServiceProvider Services(HttpContext context)
        => context.Features.Get<BffPipeline>() is not null
            ? context.RequestServices
            : throw new InvalidOperationException("The BFF endpoints need the BFF middleware. Call app.UseBff() before app.UseAuthentication().");

    private static string? NullIfEmpty(Microsoft.Extensions.Primitives.StringValues value) => value.Count == 1 && !string.IsNullOrEmpty(value[0]) ? value[0] : null;

    [LoggerMessage(Level = LogLevel.Information, Message = "A BFF sign-in failed with {Error}.")]
    private static partial void LogSignInFailed(ILogger logger, string error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A BFF sign-in failed: the code exchange at the identity provider threw {ExceptionType}.")]
    private static partial void LogProviderFailed(ILogger logger, string exceptionType);
}

/// <summary>The answer of <c>GET {BasePath}/session</c>.</summary>
/// <param name="SignedIn">Whether the request has a session.</param>
/// <param name="UserId">The <c>sub</c> claim of the access token.</param>
/// <param name="ExpiresAt">The end of the session.</param>
/// <param name="Email">The <c>email</c> claim of the access token, or <c>null</c>.</param>
/// <param name="SignInMethods">The methods of the <c>amr</c> claim, such as <c>password</c> or <c>otp</c>, or <c>null</c> without the claim.</param>
internal sealed record BffSessionState(
    bool SignedIn,
    string? UserId,
    DateTimeOffset? ExpiresAt,
    [property: MaskEmail] string? Email,
    IReadOnlyList<string>? SignInMethods);

/// <summary>The codes that the callback adds to the return path as <c>?sign_in_error=</c>.</summary>
public static class BffSignInErrors
{
    /// <summary>The callback has no sign-in cookie, the cookie is older than <see cref="BffOptions.SignInLifetime"/>, or the state differs.</summary>
    public const string InvalidState = "invalid_state";

    /// <summary>The provider sent an <c>error</c> to the callback, or no code.</summary>
    public const string ProviderError = "provider_error";

    /// <summary>The provider refused the code (<see cref="BffTokenRefusedException"/>).</summary>
    public const string CodeRefused = "code_refused";

    /// <summary>The bearer scheme refused the access token that the provider returned.</summary>
    public const string TokenRefused = "token_refused";

    /// <summary>The code exchange failed for another reason, for example a network error.</summary>
    public const string ProviderUnavailable = "provider_unavailable";
}
