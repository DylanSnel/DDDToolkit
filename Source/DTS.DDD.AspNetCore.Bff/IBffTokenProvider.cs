namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// The identity provider behind the BFF, in the terms of OpenID Connect: the authorization code flow with PKCE,
/// refresh and revoke. <c>DTS.DDD.Auth.Supabase.AspNetCore</c> implements it for Supabase Auth. An
/// implementation for a standard OpenID Connect provider, such as Entra or Keycloak, fits behind it too.
/// </summary>
public interface IBffTokenProvider
{
    /// <summary>
    /// The address of the provider's authorization endpoint for one sign-in with the code flow. The BFF
    /// redirects the browser there.
    /// </summary>
    Uri CreateAuthorizationUri(BffAuthorization authorization);

    /// <summary>Trades the code of the callback and the PKCE verifier for tokens.</summary>
    Task<BffTokens> ExchangeCodeAsync(string code, string codeVerifier, Uri redirectUri, CancellationToken cancellationToken);

    /// <summary>Trades a refresh token for new tokens.</summary>
    Task<BffTokens> RefreshAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary>
    /// Ends the session at the provider, so its refresh token no longer works. <see cref="BffSignOutScope.Everywhere"/>
    /// ends every session of the user.
    /// </summary>
    Task RevokeAsync(BffTokens tokens, BffSignOutScope scope, CancellationToken cancellationToken);
}

/// <summary>One sign-in with the code flow.</summary>
/// <param name="RedirectUri">The callback of the BFF, <c>https://{host}{BasePath}/callback</c>.</param>
/// <param name="CodeChallenge">The S256 challenge of the PKCE verifier.</param>
/// <param name="State">A random value that the BFF checks on the callback.</param>
/// <param name="Connection">The upstream provider at a broker such as Supabase Auth (<c>azure</c>), or <c>null</c>.</param>
/// <param name="LoginHint">The address the person typed, or <c>null</c>.</param>
/// <param name="Prompt">The OpenID Connect <c>prompt</c> value, such as <c>select_account</c>, or <c>null</c>.</param>
public sealed record BffAuthorization(Uri RedirectUri, string CodeChallenge, string State, string? Connection = null, string? LoginHint = null, string? Prompt = null);

/// <summary>Which sessions a sign-out ends.</summary>
public enum BffSignOutScope
{
    /// <summary>Only the session of this browser.</summary>
    ThisSession,

    /// <summary>Every session of the user, on every device.</summary>
    Everywhere,
}
