using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.AspNetCore.Bff;
using Microsoft.AspNetCore.Http;

namespace DTS.DDD.Auth.Supabase.AspNetCore;

/// <summary>
/// The settings of the Supabase part of the BFF. <see cref="SupabaseBff.AddSupabaseBff(Microsoft.Extensions.DependencyInjection.IServiceCollection, SupabaseAuthOptions, Action{SupabaseBffOptions}?)"/>
/// takes them. The project URL and the Auth URL come from <see cref="SupabaseAuthOptions"/>.
/// </summary>
public sealed class SupabaseBffOptions
{
    /// <summary>
    /// The publishable key of the project (<c>sb_publishable_…</c>) or the legacy anon key. The BFF sends it in the
    /// <c>apikey</c> header of every call to Auth, because the gateway of a hosted project refuses a call without
    /// it. Default <c>null</c>: no <c>apikey</c> header, which suits an Auth server without a gateway. A secret key
    /// (<c>sb_secret_…</c>) is refused, because the gateway would run the call with the service role. A secret key
    /// for IP forwarding goes into <see cref="IpForwardingSecretKey"/>.
    /// </summary>
    public string? PublishableKey { get; set; }

    /// <summary>
    /// A secret key of the project (<c>sb_secret_…</c>) for IP forwarding on hosted Supabase. Hosted Auth reads the
    /// IP address of the browser from the header <c>Sb-Forwarded-For</c> only when the call carries a secret key in
    /// <c>apikey</c>, and only when the project has IP forwarding on. With this key set, every call to Auth that has
    /// the IP address of a browser sends the secret key in <c>apikey</c> and the address in <c>Sb-Forwarded-For</c>.
    /// A call without an address, such as a refresh outside a request, sends <see cref="PublishableKey"/>. The
    /// gateway runs a call without a user's access token with the service role, and Auth then skips its CAPTCHA
    /// check. See "Rate limits per browser" in the BFF docs. Needs <see cref="PublishableKey"/>. Default
    /// <c>null</c>: no IP forwarding. Read the key from user secrets or an environment variable.
    /// </summary>
    [Secret]
    public string? IpForwardingSecretKey { get; set; }

    /// <summary>
    /// The header in which every call to Auth carries the IP address of the browser, such as
    /// <c>X-Client-IP</c>. Set it to the value of <c>GOTRUE_RATE_LIMIT_HEADER</c> of a self-hosted Auth, so Auth
    /// counts its rate limits per browser and not per API instance. The BFF reads the address from
    /// <see cref="ConnectionInfo.RemoteIpAddress"/>, so run <c>UseForwardedHeaders</c> first behind a proxy.
    /// Default <c>null</c>: no header.
    /// </summary>
    public string? ClientIpHeader { get; set; }

    /// <summary>
    /// The path that <c>GET {BasePath}/confirm</c> redirects to when the link has no <c>next</c> parameter, or
    /// when <c>next</c> is no local path. Default <c>/</c>.
    /// </summary>
    public string ReturnPath { get; set; } = "/";

    /// <summary>How long one call to Auth may take. Default 30 seconds.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The name of the <see cref="IHttpClientFactory"/> client that calls Auth. A host or a test can add a handler
    /// with <c>services.AddHttpClient(SupabaseBffOptions.HttpClientName)</c>.
    /// </summary>
    public const string HttpClientName = "DTS.DDD.Auth.Supabase.Bff";

    internal SupabaseBffOptions Copy() => (SupabaseBffOptions)MemberwiseClone();
}
