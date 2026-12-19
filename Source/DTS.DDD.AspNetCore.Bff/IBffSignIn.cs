using Microsoft.AspNetCore.Http;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// Starts and ends the session of a browser. The code flow endpoints of the BFF use it, and so do the sign-in
/// endpoints of a provider package that signs in without the code flow, such as a password sign-in at
/// Supabase Auth.
/// </summary>
public interface IBffSignIn
{
    /// <summary>
    /// Makes a session for <paramref name="tokens"/>, stores it (in the store or in the encrypted cookie) and
    /// sets the session cookie on the response. Validates the access token with the bearer scheme first and
    /// takes the user id from its <c>sub</c> claim.
    /// </summary>
    /// <exception cref="BffTokenRefusedException">The bearer scheme refuses the access token.</exception>
    /// <exception cref="InvalidOperationException">The request did not pass the middleware of <c>UseBff()</c>.</exception>
    Task SignInAsync(HttpContext context, BffTokens tokens, CancellationToken cancellationToken);

    /// <summary>
    /// Revokes the tokens at the provider, deletes the session (or every session of the user) and expires the
    /// cookie. Does nothing when the request has no session.
    /// </summary>
    Task SignOutAsync(HttpContext context, BffSignOutScope scope, CancellationToken cancellationToken);

    /// <summary>
    /// The fresh access token of the request's session, refreshed when it expires within
    /// <see cref="BffOptions.RefreshBefore"/>, or <c>null</c> when the request has no session. A provider package
    /// uses it to call the provider for the signed-in person, for example to register a passkey.
    /// </summary>
    Task<string?> AccessTokenAsync(HttpContext context, CancellationToken cancellationToken);
}
