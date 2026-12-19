using System.Text.Json;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// Reads the claims <c>email</c> and <c>amr</c> from the payload of an access token for <c>GET {BasePath}/session</c>.
/// The bearer scheme validated the token at sign-in, so this class checks no signature.
/// </summary>
internal static class BffTokenClaims
{
    /// <summary>
    /// The <c>email</c> claim and the sign-in methods of the <c>amr</c> claim. An <c>amr</c> entry is a string, as in
    /// OpenID Connect (<c>["pwd", "mfa"]</c>), or an object with a <c>method</c>, as Supabase Auth writes it
    /// (<c>[{ "method": "password", "timestamp": 1700000000 }]</c>). Both are <c>null</c> when the token has no such
    /// claim or is no JWT.
    /// </summary>
    public static (string? Email, IReadOnlyList<string>? SignInMethods) Of(string accessToken)
    {
        var parts = accessToken.Split('.');
        if (parts.Length != 3)
        {
            return (null, null);
        }

        try
        {
            using var payload = JsonDocument.Parse(System.Buffers.Text.Base64Url.DecodeFromChars(parts[1]));
            if (payload.RootElement.ValueKind != JsonValueKind.Object)
            {
                return (null, null);
            }

            var email = payload.RootElement.TryGetProperty("email", out var value) && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text
                ? text
                : null;

            return (email, MethodsOf(payload.RootElement));
        }
        catch (Exception exception) when (exception is JsonException or FormatException)
        {
            return (null, null);
        }
    }

    private static List<string>? MethodsOf(JsonElement payload)
    {
        if (!payload.TryGetProperty("amr", out var amr) || amr.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var methods = new List<string>();
        foreach (var entry in amr.EnumerateArray())
        {
            var method = entry.ValueKind switch
            {
                JsonValueKind.String => entry.GetString(),
                JsonValueKind.Object when entry.TryGetProperty("method", out var named) && named.ValueKind == JsonValueKind.String => named.GetString(),
                _ => null,
            };

            if (method is { Length: > 0 } && !methods.Contains(method, StringComparer.Ordinal))
            {
                methods.Add(method);
            }
        }

        return methods;
    }
}
