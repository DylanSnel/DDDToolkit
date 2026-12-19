using DTS.DDD.Abstractions.Attributes;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// The tokens of one session at the identity provider. The BFF keeps them on the server or in an encrypted
/// cookie, and never sends them to the browser.
/// </summary>
/// <param name="AccessToken">The access token that the API validates with its bearer scheme.</param>
/// <param name="RefreshToken">The refresh token. A provider with rotation returns a new one on every refresh.</param>
/// <param name="ExpiresAt">When <paramref name="AccessToken"/> expires.</param>
public sealed record BffTokens([property: Secret] string AccessToken, [property: Secret] string RefreshToken, DateTimeOffset ExpiresAt);
