using DTS.DDD.Abstractions.Attributes;

namespace DTS.DDD.Security;

/// <summary>
/// A bearer token as <see cref="BearerTokens.New"/> makes it: the text to hand out, once, and the digest to keep.
/// </summary>
/// <param name="Token">
/// The token, <see cref="BearerTokens.TokenLength"/> characters of base64url. Whoever holds it is let in, so it
/// is handed to the one person meant to have it and kept nowhere: not in a store, a log, an event or a refusal's
/// arguments.
/// </param>
/// <param name="Digest">
/// The SHA-256 digest of the token's bytes, <see cref="BearerTokens.DigestLength"/> bytes: what a module stores,
/// and finds the token's row by.
/// </param>
public readonly record struct BearerToken([Secret] string Token, byte[] Digest)
{
    /// <summary>
    /// Prints only the type name, so a token in an interpolated log line stays out of the log. DTS.DDD does not run
    /// the generator of <c>[Secret]</c>, so the record declares <c>ToString</c> itself.
    /// </summary>
    public override string ToString() => nameof(BearerToken);
}
