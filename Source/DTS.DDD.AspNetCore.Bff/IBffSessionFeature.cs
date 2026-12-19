namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// The session of a request that came with the session cookie. The BFF middleware sets it in
/// <c>HttpContext.Features</c>. On a websocket the feature stays for the life of the connection, so an
/// application can look up <see cref="Key"/> in the <see cref="IBffSessionStore"/> and close the socket when the
/// session is gone.
/// </summary>
public interface IBffSessionFeature
{
    /// <summary>The key of the session: the SHA-256 hash of the cookie value, as lowercase hex.</summary>
    string Key { get; }

    /// <summary>The <c>sub</c> claim of the access token.</summary>
    string UserId { get; }

    /// <summary>When the access token of this request expires.</summary>
    DateTimeOffset AccessTokenExpiresAt { get; }

    /// <summary>When the session ends: the sign-in time plus <see cref="BffOptions.SessionLifetime"/>.</summary>
    DateTimeOffset EndsAt { get; }
}
