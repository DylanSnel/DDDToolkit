using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using DTS.DDD.AspNetCore.Bff;
using Microsoft.AspNetCore.Http;

namespace DTS.DDD.Auth.Supabase.AspNetCore;

/// <summary>The settings of the BFF after <see cref="SupabaseBff.AddSupabaseBff(Microsoft.Extensions.DependencyInjection.IServiceCollection, SupabaseAuthOptions, Action{SupabaseBffOptions}?)"/> checked them.</summary>
/// <param name="Auth">The address of Auth with a trailing slash, such as <c>https://ref.supabase.co/auth/v1/</c>.</param>
/// <param name="PublishableKey">The value of the <c>apikey</c> header, or <c>null</c>.</param>
/// <param name="ClientIpHeader">The header for the IP address of the browser, or <c>null</c>.</param>
/// <param name="IpForwardingSecretKey">The secret key that a call with <c>Sb-Forwarded-For</c> sends in <c>apikey</c>, or <c>null</c>.</param>
/// <param name="ReturnPath">The local path that <c>/confirm</c> redirects to without a valid <c>next</c>.</param>
internal sealed record SupabaseBffSettings(Uri Auth, string? PublishableKey, string? ClientIpHeader, string? IpForwardingSecretKey, string ReturnPath)
{
    // Writes *** for the secret key, so ToString() and a log of the settings do not show it.
    private bool PrintMembers(System.Text.StringBuilder builder)
    {
        builder.Append($"Auth = {Auth}, PublishableKey = {PublishableKey}, ClientIpHeader = {ClientIpHeader}, ");
        builder.Append($"IpForwardingSecretKey = {(IpForwardingSecretKey is null ? "" : "***")}, ReturnPath = {ReturnPath}");
        return true;
    }
}

/// <summary>The answer of Auth to one call.</summary>
internal readonly record struct AuthAnswer(int Status, byte[] Body)
{
    public bool Succeeded => Status is >= 200 and <= 299;

    public JsonElement Json()
    {
        try
        {
            using var document = JsonDocument.Parse(Body);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return default;
        }
    }

    /// <summary>
    /// The error code of Auth. Auth writes it in <c>code</c> (API version 2024-01-01), in <c>error_code</c>
    /// (the initial version) or, for an OAuth error of <c>/token</c>, in <c>error</c>.
    /// </summary>
    public string? ErrorCode()
    {
        var json = Json();
        if (json.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var name in (ReadOnlySpan<string>)["code", "error_code", "error"])
        {
            if (json.TryGetProperty(name, out var code) && code.ValueKind == JsonValueKind.String && IsCode(code.GetString()))
            {
                return code.GetString();
            }
        }

        return null;
    }

    /// <summary>The reasons of a <c>weak_password</c> error, such as <c>length</c> or <c>pwned</c>.</summary>
    public string[]? WeakPasswordReasons()
    {
        var json = Json();
        if (json.ValueKind == JsonValueKind.Object
            && json.TryGetProperty("weak_password", out var weak)
            && weak.ValueKind == JsonValueKind.Object
            && weak.TryGetProperty("reasons", out var reasons)
            && reasons.ValueKind == JsonValueKind.Array)
        {
            return [.. reasons.EnumerateArray().Where(reason => reason.ValueKind == JsonValueKind.String && IsCode(reason.GetString())).Select(reason => reason.GetString()!)];
        }

        return null;
    }

    /// <summary>
    /// The tokens of a session answer (<c>access_token</c>, <c>refresh_token</c>, <c>expires_at</c> or
    /// <c>expires_in</c>), or <c>null</c> when the answer has no session, such as a sign-up that waits for the
    /// confirmation mail.
    /// </summary>
    public BffTokens? Tokens(DateTimeOffset now)
    {
        var json = Json();
        if (json.ValueKind != JsonValueKind.Object
            || !json.TryGetProperty("access_token", out var access) || access.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(access.GetString())
            || !json.TryGetProperty("refresh_token", out var refresh) || refresh.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(refresh.GetString()))
        {
            return null;
        }

        DateTimeOffset expiresAt;
        if (json.TryGetProperty("expires_at", out var at) && at.ValueKind == JsonValueKind.Number && at.TryGetInt64(out var seconds))
        {
            expiresAt = DateTimeOffset.FromUnixTimeSeconds(seconds);
        }
        else if (json.TryGetProperty("expires_in", out var @in) && @in.ValueKind == JsonValueKind.Number && @in.TryGetInt64(out var lifetime))
        {
            expiresAt = now.AddSeconds(lifetime);
        }
        else
        {
            return null;
        }

        return new BffTokens(access.GetString()!, refresh.GetString()!, expiresAt);
    }

    private static bool IsCode(string? text)
    {
        if (text is not { Length: > 0 and <= 64 })
        {
            return false;
        }

        foreach (var character in text)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('_' or '-' or '.'))
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>
/// Calls Supabase Auth (GoTrue) for the BFF. Every call carries the header <c>X-Supabase-Api-Version: 2024-01-01</c>,
/// so Auth writes its error code in <c>code</c>. The <c>apikey</c> header holds the publishable key when one is set.
/// When <see cref="SupabaseBffSettings.IpForwardingSecretKey"/> is set and the call has the IP address of a browser,
/// <c>apikey</c> holds the secret key and <c>Sb-Forwarded-For</c> holds the address. The header
/// <see cref="SupabaseBffSettings.ClientIpHeader"/> also holds the address when that header is set.
/// </summary>
internal sealed class SupabaseAuthClient(IHttpClientFactory clients, SupabaseBffSettings settings, IHttpContextAccessor requests)
{
    internal const string ApiVersionHeader = "X-Supabase-Api-Version";

    internal const string ApiVersion = "2024-01-01";

    /// <summary>The header from which hosted Supabase Auth reads the IP address of the end user.</summary>
    internal const string ForwardedForHeader = "Sb-Forwarded-For";

    public Task<AuthAnswer> SendAsync(HttpMethod method, string path, JsonNode? body, string? accessToken, CancellationToken cancellationToken)
        => SendAsync(method, path, body, accessToken, requests.HttpContext, cancellationToken);

    public async Task<AuthAnswer> SendAsync(HttpMethod method, string path, JsonNode? body, string? accessToken, HttpContext? browser, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, new Uri(settings.Auth, path));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.TryAddWithoutValidation(ApiVersionHeader, ApiVersion);

        var ip = ClientIpOf(browser);
        if (settings.IpForwardingSecretKey is { } secret && ip is not null)
        {
            // The gateway accepts Sb-Forwarded-For only with a secret key in apikey.
            request.Headers.TryAddWithoutValidation("apikey", secret);
            request.Headers.TryAddWithoutValidation(ForwardedForHeader, ip);
        }
        else if (settings.PublishableKey is { } key)
        {
            request.Headers.TryAddWithoutValidation("apikey", key);
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        if (settings.ClientIpHeader is { } header && ip is not null)
        {
            request.Headers.TryAddWithoutValidation(header, ip);
        }

        if (body is not null)
        {
            request.Content = new StringContent(body.ToJsonString(), System.Text.Encoding.UTF8, "application/json");
        }

        var http = clients.CreateClient(SupabaseBffOptions.HttpClientName);
        using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        return new AuthAnswer((int)response.StatusCode, content);
    }

    /// <summary>The address of the browser, with an IPv4 address in its IPv4 form (<c>203.0.113.7</c> for <c>::ffff:203.0.113.7</c>).</summary>
    internal static string? ClientIpOf(HttpContext? browser)
        => browser?.Connection.RemoteIpAddress is { } address
            ? (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString()
            : null;
}
