using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DTS.DDD.AspNetCore.Bff.Tests.Infrastructure;

/// <summary>Access tokens that the tests sign with a key of their own (HS256), for the JWT bearer scheme of the test application.</summary>
internal static class TestTokens
{
    public const string Issuer = "https://auth.example.test";
    public const string Audience = "authenticated";

    public static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("a-signing-key-for-the-bff-tests-of-at-least-32-bytes"));

    /// <summary>A token for <paramref name="userId"/> that expires at <paramref name="expiresAt"/>.</summary>
    public static string For(string userId, DateTimeOffset expiresAt, SecurityKey? signedWith = null, IReadOnlyDictionary<string, object>? claims = null)
    {
        var all = new Dictionary<string, object> { ["sub"] = userId, ["role"] = "authenticated", ["jti"] = Guid.NewGuid().ToString() };
        foreach (var (name, value) in claims ?? new Dictionary<string, object>())
        {
            all[name] = value;
        }

        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            IssuedAt = DateTime.UtcNow.AddMinutes(-1),
            NotBefore = DateTime.UtcNow.AddMinutes(-1),
            Expires = expiresAt.UtcDateTime,
            Claims = all,
            SigningCredentials = new SigningCredentials(signedWith ?? Key, SecurityAlgorithms.HmacSha256),
        });
    }
}
