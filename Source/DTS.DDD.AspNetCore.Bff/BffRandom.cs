using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>Random values and hashes for cookies, PKCE and state.</summary>
internal static class BffRandom
{
    /// <summary>32 random bytes, base64url.</summary>
    public static string NewValue() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    /// <summary>The SHA-256 hash of <paramref name="value"/>, as lowercase hex. A store keeps a session under this key.</summary>
    public static string KeyOf(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    /// <summary>The S256 PKCE challenge of <paramref name="verifier"/>, which is the base64url of its SHA-256 hash.</summary>
    public static string ChallengeOf(string verifier) => Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    /// <summary>Compares two strings in a time that does not depend on where they differ.</summary>
    public static bool SameValue(string? left, string? right)
        => left is not null && right is not null
           && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));
}
