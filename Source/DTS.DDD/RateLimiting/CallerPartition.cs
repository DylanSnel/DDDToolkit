using System.Net;
using System.Net.Sockets;

namespace DTS.DDD.RateLimiting;

/// <summary>
/// The partition of a caller: the counter that the caller's requests take permits from. A signed-in caller has the
/// partition <c>user:&lt;id&gt;</c>. A caller without a sign-in has <c>ip:&lt;address&gt;</c>, or
/// <c>trusted-ip:&lt;address&gt;</c> in a trusted network. An IPv6 address counts per /64 block, because one device
/// often gets a whole /64 block.
/// </summary>
/// <param name="Key">The key of the counter.</param>
/// <param name="Trusted">Whether the caller comes from a trusted network.</param>
public readonly record struct CallerPartition(string Key, bool Trusted)
{
    /// <summary>The partition of a signed-in caller. A signed-in caller counts per user, also in a trusted network.</summary>
    /// <param name="user">The id of the user, such as the <c>sub</c> claim.</param>
    public static CallerPartition OfUser(string user) => new("user:" + user, false);

    /// <summary>The partition of a caller without a sign-in.</summary>
    /// <param name="address">The address of the caller, or null when the host knows none.</param>
    /// <param name="trusted">The trusted networks, or null.</param>
    public static CallerPartition OfAddress(IPAddress? address, ITrustedNetworks? trusted)
    {
        if (address is null)
        {
            return new("ip:unknown", false);
        }

        var isTrusted = trusted?.Contains(address) == true;
        return new((isTrusted ? "trusted-ip:" : "ip:") + Block(address), isTrusted);
    }

    /// <summary>The address as text, with an IPv6 address cut to its /64 block (<c>2001:db8:1:2::/64</c>).</summary>
    public static string Block(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.IsIPv4MappedToIPv6)
        {
            return address.MapToIPv4().ToString();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes) + "/64";
    }
}
