namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// One signed-in browser. A store keeps it under <see cref="Key"/>, the SHA-256 hash of the cookie value, so a
/// copy of the store holds no usable cookie.
/// </summary>
/// <param name="Key">The SHA-256 hash of the cookie value, as lowercase hex.</param>
/// <param name="UserId">The <c>sub</c> claim of the access token.</param>
/// <param name="Tokens">The tokens at the identity provider.</param>
/// <param name="CreatedAt">When the person signed in.</param>
/// <param name="LastSeenAt">When the API last read the session for a request.</param>
public sealed record BffSession(string Key, string UserId, BffTokens Tokens, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt);
