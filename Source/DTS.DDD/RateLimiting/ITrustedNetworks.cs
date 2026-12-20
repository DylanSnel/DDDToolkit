using System.Net;
using Microsoft.Extensions.Configuration;

namespace DTS.DDD.RateLimiting;

/// <summary>
/// Says whether an IP address lies in a trusted network, such as the network of a company with hundreds of people
/// behind one address. A caller from a trusted network gets the <see cref="RateLimitAttribute.TrustedPermits"/> of a
/// limit. The default implementation reads CIDR blocks from <c>RateLimits:TrustedNetworks</c> in configuration. An
/// application can register its own, for example one that reads the networks of its tenants.
/// </summary>
public interface ITrustedNetworks
{
    /// <summary>Whether <paramref name="address"/> lies in a trusted network.</summary>
    bool Contains(IPAddress address);
}

/// <summary>
/// The trusted networks in <c>RateLimits:TrustedNetworks</c> of configuration, a list of CIDR blocks such as
/// <c>203.0.113.0/24</c> and <c>2001:db8::/48</c>.
/// </summary>
public sealed class ConfiguredTrustedNetworks : ITrustedNetworks
{
    private readonly IPNetwork[] _networks;

    /// <summary>The networks in <paramref name="configuration"/>, or none.</summary>
    /// <exception cref="InvalidOperationException">An entry is no CIDR block.</exception>
    public ConfiguredTrustedNetworks(IConfiguration? configuration)
    {
        var entries = configuration?.GetSection(RateLimitCatalogue.Section).GetSection("TrustedNetworks").GetChildren() ?? [];
        _networks = [.. entries
            .Select(static entry => entry.Value)
            .OfType<string>()
            .Select(static text => IPNetwork.TryParse(text, out var network)
                ? network
                : throw new InvalidOperationException($"RateLimits:TrustedNetworks holds '{text}', which is no CIDR block such as 203.0.113.0/24."))];
    }

    /// <inheritdoc />
    public bool Contains(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);

        var plain = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        return _networks.Any(network => network.Contains(plain));
    }
}
