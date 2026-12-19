using System.Text.Json.Nodes;
using DTS.DDD.AspNetCore.Bff;

namespace DTS.DDD.Auth.Supabase.AspNetCore;

/// <summary>
/// The <see cref="IBffTokenProvider"/> for Supabase Auth (GoTrue). <see cref="SupabaseBff.AddSupabaseBff(Microsoft.Extensions.DependencyInjection.IServiceCollection, SupabaseAuthOptions, Action{SupabaseBffOptions}?)"/>
/// registers it.
/// <list type="bullet">
/// <item><see cref="CreateAuthorizationUri"/> returns <c>{auth}/authorize?provider=…&amp;redirect_to=…&amp;code_challenge=…&amp;code_challenge_method=s256</c>.</item>
/// <item><see cref="ExchangeCodeAsync"/> sends <c>POST /token?grant_type=pkce</c>.</item>
/// <item><see cref="RefreshAsync"/> sends <c>POST /token?grant_type=refresh_token</c>.</item>
/// <item><see cref="RevokeAsync"/> sends <c>POST /logout?scope=local</c> or <c>scope=global</c> with the access token.</item>
/// </list>
/// When Auth refuses a code or a refresh token with a 4xx status other than 408 and 429, such as 400
/// <c>refresh_token_not_found</c>, <c>refresh_token_already_used</c> or <c>invalid_grant</c>, or 403
/// <c>session_not_found</c>, the provider throws <see cref="BffTokenRefusedException"/>. Its
/// <see cref="Exception.InnerException"/> is a <see cref="SupabaseAuthException"/> with the status and the error
/// code of Auth. The BFF then ends the session. A 5xx status, 408, 429 or a network error throws another
/// exception, and the BFF keeps the session.
/// </summary>
internal sealed class SupabaseBffTokenProvider(SupabaseAuthClient auth, SupabaseBffSettings settings, TimeProvider time) : IBffTokenProvider
{
    /// <summary>
    /// Auth keeps the <c>state</c> parameter for its own flow with the upstream provider. The BFF therefore puts
    /// its state into the query of <c>redirect_to</c>. Auth keeps that query and adds <c>code</c> to it, so the
    /// callback receives <c>?state=…&amp;code=…</c>. The allow list of Auth (<c>GOTRUE_URI_ALLOW_LIST</c>) must accept
    /// the callback with a query, for example <c>https://*.example.com/bff/callback**</c>.
    /// </summary>
    /// <remarks>
    /// Auth passes every query parameter that it does not reserve on to the upstream provider. <c>login_hint</c>
    /// and <c>prompt</c> reach Microsoft Entra that way.
    /// </remarks>
    public Uri CreateAuthorizationUri(BffAuthorization authorization)
    {
        ArgumentNullException.ThrowIfNull(authorization);
        if (string.IsNullOrWhiteSpace(authorization.Connection))
        {
            throw new ArgumentException(
                "Supabase Auth signs in with the code flow only through an upstream provider. Set BffAuthorization.Connection to the provider name of Auth, such as azure.",
                nameof(authorization));
        }

        var redirect = new UriBuilder(authorization.RedirectUri);
        var stateQuery = "state=" + Uri.EscapeDataString(authorization.State);
        redirect.Query = string.IsNullOrEmpty(redirect.Query) ? stateQuery : redirect.Query.TrimStart('?') + "&" + stateQuery;

        var query = new List<string>
        {
            "provider=" + Uri.EscapeDataString(authorization.Connection),
            "redirect_to=" + Uri.EscapeDataString(redirect.Uri.AbsoluteUri),
            "code_challenge=" + Uri.EscapeDataString(authorization.CodeChallenge),
            "code_challenge_method=s256",
        };

        if (!string.IsNullOrWhiteSpace(authorization.LoginHint))
        {
            query.Add("login_hint=" + Uri.EscapeDataString(authorization.LoginHint));
        }

        if (!string.IsNullOrWhiteSpace(authorization.Prompt))
        {
            query.Add("prompt=" + Uri.EscapeDataString(authorization.Prompt));
        }

        return new Uri(settings.Auth, "authorize?" + string.Join("&", query));
    }

    public async Task<BffTokens> ExchangeCodeAsync(string code, string codeVerifier, Uri redirectUri, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(codeVerifier);

        var answer = await auth.SendAsync(
            HttpMethod.Post,
            "token?grant_type=pkce",
            new JsonObject { ["auth_code"] = code, ["code_verifier"] = codeVerifier },
            accessToken: null,
            cancellationToken).ConfigureAwait(false);

        return TokensOf(answer, "exchanging a code");
    }

    public async Task<BffTokens> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refreshToken);

        var answer = await auth.SendAsync(
            HttpMethod.Post,
            "token?grant_type=refresh_token",
            new JsonObject { ["refresh_token"] = refreshToken },
            accessToken: null,
            cancellationToken).ConfigureAwait(false);

        return TokensOf(answer, "refreshing a session");
    }

    /// <summary>
    /// Sends <c>POST /logout</c> with the access token. Auth needs a valid access token for the call, so the
    /// provider first refreshes an access token that expires within 30 seconds. A session that Auth no longer
    /// knows (a refused refresh, or 401, 403 or 404 on the logout) counts as revoked.
    /// </summary>
    public async Task RevokeAsync(BffTokens tokens, BffSignOutScope scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tokens);

        var accessToken = tokens.AccessToken;
        if (tokens.ExpiresAt <= time.GetUtcNow().AddSeconds(30))
        {
            try
            {
                accessToken = (await RefreshAsync(tokens.RefreshToken, cancellationToken).ConfigureAwait(false)).AccessToken;
            }
            catch (BffTokenRefusedException)
            {
                return;
            }
        }

        var path = scope == BffSignOutScope.Everywhere ? "logout?scope=global" : "logout?scope=local";
        var answer = await auth.SendAsync(HttpMethod.Post, path, body: null, accessToken, cancellationToken).ConfigureAwait(false);
        if (answer.Succeeded || answer.Status is 401 or 403 or 404)
        {
            return;
        }

        throw new SupabaseAuthException(answer.Status, answer.ErrorCode(), "revoking a session");
    }

    private BffTokens TokensOf(AuthAnswer answer, string operation)
    {
        if (answer.Succeeded)
        {
            return answer.Tokens(time.GetUtcNow()) ?? throw new SupabaseAuthException(answer.Status, null, operation + " (the answer holds no session)");
        }

        var failure = new SupabaseAuthException(answer.Status, answer.ErrorCode(), operation);
        throw IsRefusal(answer.Status) ? new BffTokenRefusedException(failure.Message, failure) : failure;
    }

    /// <summary>A 4xx status refuses the token. 408 and 429 ask the BFF to try again later, so they keep the session.</summary>
    private static bool IsRefusal(int status) => status is >= 400 and <= 499 and not 408 and not 429;
}
