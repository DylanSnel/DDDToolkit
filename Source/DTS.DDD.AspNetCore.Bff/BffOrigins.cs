using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>The Origin check and the CSRF header check.</summary>
internal sealed class BffOrigins(IOptions<BffOptions> options)
{
    private readonly BffOptions _options = options.Value;

    /// <summary>
    /// Whether <paramref name="origin"/> may use the session cookie. An origin passes when it is the origin of the
    /// request itself, when <see cref="BffOptions.Origins"/> lists it, or when <see cref="BffOptions.IsAllowedOrigin"/>
    /// returns <c>true</c>. The value <c>null</c>, which a browser sends for a sandboxed page, never passes.
    /// </summary>
    public bool IsAllowed(HttpRequest request, string origin)
    {
        var trimmed = origin.TrimEnd('/');
        if (trimmed.Length == 0 || trimmed.Equals("null", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.Equals(trimmed, $"{request.Scheme}://{request.Host.Value}", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var allowed in _options.Origins)
        {
            if (string.Equals(trimmed, allowed.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return _options.IsAllowedOrigin?.Invoke(trimmed) == true;
    }

    /// <summary>
    /// Whether the request carries <c>{CsrfHeader}: 1</c> and an allowed Origin. Without an Origin header the
    /// request passes only when <paramref name="originRequired"/> is <c>false</c>.
    /// </summary>
    public bool PassesCsrf(HttpRequest request, bool originRequired)
        => request.Headers[_options.CsrfHeader] is ["1"] && OriginPasses(request, originRequired);

    /// <summary>
    /// Whether the Origin header of the request is allowed. A request with more than one Origin header fails. A
    /// request without one passes unless <paramref name="required"/> is <c>true</c>.
    /// </summary>
    public bool OriginPasses(HttpRequest request, bool required)
        => request.Headers.Origin.Count switch
        {
            0 => !required,
            1 => IsAllowed(request, request.Headers.Origin[0] ?? string.Empty),
            _ => false,
        };
}
