using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// Finds, refreshes, starts and ends the session of a request. With a registered <see cref="IBffSessionStore"/> the
/// session lives in the store. Without one it lives in the encrypted session cookie.
/// </summary>
internal sealed partial class BffSessions(
    IOptions<BffOptions> options,
    IBffTokenProvider provider,
    BffCookies cookies,
    BffCookieRefreshes cookieRefreshes,
    BffAccessTokens accessTokens,
    TimeProvider time,
    ILogger<BffSessions> logger) : IBffSignIn
{
    private readonly BffOptions _options = options.Value;

    /// <summary>
    /// The session of the request, or <c>null</c>. Reads the session once per request and refreshes its access
    /// token when it expires within <see cref="BffOptions.RefreshBefore"/>. A session that is gone, ended or
    /// refused expires the cookie.
    /// </summary>
    public async Task<BffRequestSession?> FindAsync(HttpContext context, CancellationToken cancellationToken)
    {
        if (context.Features.Get<BffFoundSession>() is { } found)
        {
            return found.Session;
        }

        var session = await LoadAsync(context, cancellationToken).ConfigureAwait(false);
        Remember(context, session);
        return session;
    }

    /// <inheritdoc />
    public async Task SignInAsync(HttpContext context, BffTokens tokens, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(tokens);

        var userId = await accessTokens.UserIdOfAsync(tokens.AccessToken, cancellationToken).ConfigureAwait(false);

        // Without the middleware a sign-in endpoint has no CSRF check and no Origin check.
        if (context.Features.Get<BffPipeline>() is null)
        {
            throw new InvalidOperationException("A BFF sign-in needs the BFF middleware. Call app.UseBff() before app.UseAuthentication().");
        }

        // A session that the browser had before ends, so a cookie that someone planted before the sign-in opens nothing.
        await EndAsync(context, BffSignOutScope.ThisSession, cancellationToken).ConfigureAwait(false);

        var now = time.GetUtcNow();
        var endsAt = now + _options.SessionLifetime;
        var id = BffRandom.NewValue();
        var key = BffRandom.KeyOf(id);

        if (StoreOf(context) is { } store)
        {
            await store.CreateAsync(new BffSession(key, userId, tokens, now, now), cancellationToken).ConfigureAwait(false);
            cookies.WriteSessionValue(context, id, endsAt);
        }
        else
        {
            cookies.WriteSessionValue(context, cookies.Protect(new BffCookieSession(id, userId, tokens, now, now)), endsAt);
        }

        Remember(context, new BffRequestSession(key, userId, tokens, endsAt));
        LogSignedIn(logger, userId);
    }

    /// <inheritdoc />
    public async Task SignOutAsync(HttpContext context, BffSignOutScope scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        await EndAsync(context, scope, cancellationToken).ConfigureAwait(false);
        cookies.ExpireSession(context);
        Remember(context, null);
    }

    /// <inheritdoc />
    public async Task<string?> AccessTokenAsync(HttpContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        return (await FindAsync(context, cancellationToken).ConfigureAwait(false))?.AccessToken;
    }

    private async Task<BffRequestSession?> LoadAsync(HttpContext context, CancellationToken cancellationToken)
    {
        if (cookies.ReadSessionValue(context) is not { Length: > 0 } value)
        {
            if (cookies.HasSessionCookie(context))
            {
                cookies.ExpireSession(context);
            }

            return null;
        }

        return StoreOf(context) is { } store
            ? await LoadFromStoreAsync(context, store, value, cancellationToken).ConfigureAwait(false)
            : await LoadFromCookieAsync(context, value).ConfigureAwait(false);
    }

    private async Task<BffRequestSession?> LoadFromStoreAsync(HttpContext context, IBffSessionStore store, string value, CancellationToken cancellationToken)
    {
        var key = BffRandom.KeyOf(value);
        var session = await store.FindAsync(key, cancellationToken).ConfigureAwait(false);
        var now = time.GetUtcNow();

        if (session is null)
        {
            cookies.ExpireSession(context);
            return null;
        }

        if (session.CreatedAt + _options.SessionLifetime <= now)
        {
            await store.DeleteAsync(key, cancellationToken).ConfigureAwait(false);
            cookies.ExpireSession(context);
            return null;
        }

        if (session.Tokens.ExpiresAt <= now + _options.RefreshBefore)
        {
            var found = session;
            try
            {
                session = await store.RefreshAsync(
                    key,
                    now + _options.RefreshBefore,
                    (current, cancellation) => provider.RefreshAsync(current.Tokens.RefreshToken, cancellation),
                    cancellationToken).ConfigureAwait(false);
            }
            catch (BffTokenRefusedException)
            {
                LogRefreshRefused(logger, found.UserId);
                await store.DeleteAsync(key, cancellationToken).ConfigureAwait(false);
                cookies.ExpireSession(context);
                return null;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogRefreshFailed(logger, found.UserId, exception.GetType().Name);
                if (found.Tokens.ExpiresAt <= now)
                {
                    return null;
                }

                session = found;
            }

            if (session is null)
            {
                cookies.ExpireSession(context);
                return null;
            }
        }

        await store.TouchAsync(key, now, cancellationToken).ConfigureAwait(false);
        return new BffRequestSession(key, session.UserId, session.Tokens, session.CreatedAt + _options.SessionLifetime);
    }

    private async Task<BffRequestSession?> LoadFromCookieAsync(HttpContext context, string value)
    {
        var session = cookies.Unprotect(value);
        var now = time.GetUtcNow();

        if (session is null || session.CreatedAt + _options.SessionLifetime <= now)
        {
            cookies.ExpireSession(context);
            return null;
        }

        var key = BffRandom.KeyOf(session.Id);
        var endsAt = session.CreatedAt + _options.SessionLifetime;

        if (session.Tokens.ExpiresAt <= now + _options.RefreshBefore)
        {
            try
            {
                // Without a cancellation token: the parallel requests of this session wait for the same refresh.
                var tokens = await cookieRefreshes.RefreshAsync(key, session.Tokens, () => provider.RefreshAsync(session.Tokens.RefreshToken, CancellationToken.None)).ConfigureAwait(false);
                session = session with { Tokens = tokens, LastSeenAt = now };
                cookies.WriteSessionValue(context, cookies.Protect(session), endsAt);
            }
            catch (BffTokenRefusedException)
            {
                LogRefreshRefused(logger, session.UserId);
                cookies.ExpireSession(context);
                return null;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogRefreshFailed(logger, session.UserId, exception.GetType().Name);
                if (session.Tokens.ExpiresAt <= now)
                {
                    return null;
                }
            }
        }

        return new BffRequestSession(key, session.UserId, session.Tokens, endsAt);
    }

    /// <summary>Revokes the tokens of the request's session at the provider and deletes the session. Expires no cookie.</summary>
    private async Task EndAsync(HttpContext context, BffSignOutScope scope, CancellationToken cancellationToken)
    {
        if (cookies.ReadSessionValue(context) is not { Length: > 0 } value)
        {
            return;
        }

        var store = StoreOf(context);
        string key;
        string userId;
        BffTokens tokens;

        if (store is not null)
        {
            key = BffRandom.KeyOf(value);
            if (await store.FindAsync(key, cancellationToken).ConfigureAwait(false) is not { } session)
            {
                return;
            }

            (userId, tokens) = (session.UserId, session.Tokens);
        }
        else
        {
            if (cookies.Unprotect(value) is not { } session)
            {
                return;
            }

            (key, userId, tokens) = (BffRandom.KeyOf(session.Id), session.UserId, session.Tokens);
        }

        try
        {
            await provider.RevokeAsync(tokens, scope, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Best effort: the session ends here whatever the provider does. The log holds no token.
            LogRevokeFailed(logger, userId, exception.GetType().Name);
        }

        if (store is not null)
        {
            await (scope == BffSignOutScope.Everywhere
                ? store.DeleteForUserAsync(userId, cancellationToken)
                : store.DeleteAsync(key, cancellationToken)).ConfigureAwait(false);
        }
        else
        {
            cookieRefreshes.Forget(key);
        }

        LogSignedOut(logger, userId, scope);
    }

    private static IBffSessionStore? StoreOf(HttpContext context) => context.RequestServices.GetService<IBffSessionStore>();

    private static void Remember(HttpContext context, BffRequestSession? session)
    {
        context.Features.Set(new BffFoundSession(session));
        context.Features.Set<IBffSessionFeature>(session);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "BFF session started for user {UserId}.")]
    private static partial void LogSignedIn(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "BFF session ended for user {UserId} with scope {Scope}.")]
    private static partial void LogSignedOut(ILogger logger, string userId, BffSignOutScope scope);

    [LoggerMessage(Level = LogLevel.Information, Message = "The identity provider refused the refresh token of user {UserId}. The BFF session ends.")]
    private static partial void LogRefreshRefused(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The refresh for user {UserId} failed with {ExceptionType}. The BFF session stays.")]
    private static partial void LogRefreshFailed(ILogger logger, string userId, string exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The revoke at the identity provider for user {UserId} failed with {ExceptionType}. The BFF session ends anyway.")]
    private static partial void LogRevokeFailed(ILogger logger, string userId, string exceptionType);
}

/// <summary>The session that <see cref="BffSessions.FindAsync"/> found for a request, or <c>null</c>.</summary>
internal sealed record BffFoundSession(BffRequestSession? Session);

/// <summary>The session of one request, with the access token that the bearer scheme validates.</summary>
internal sealed class BffRequestSession(string key, string userId, BffTokens tokens, DateTimeOffset endsAt) : IBffSessionFeature
{
    public string Key => key;

    public string UserId => userId;

    public string AccessToken => tokens.AccessToken;

    public DateTimeOffset AccessTokenExpiresAt => tokens.ExpiresAt;

    public DateTimeOffset EndsAt => endsAt;
}
