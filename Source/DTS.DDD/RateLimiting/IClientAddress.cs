using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace DTS.DDD.RateLimiting;

/// <summary>
/// The IP address of the caller of the current request. <see cref="RateLimitBehavior{TMessage, TResponse}"/> counts a
/// caller without a sign-in by this address. <c>DTS.DDD.Auth.Supabase.AspNetCore</c> registers the implementation
/// that reads <c>HttpContext.Connection.RemoteIpAddress</c>. Behind a proxy, the host runs <c>UseForwardedHeaders</c>
/// first.
/// </summary>
public interface IClientAddress
{
    /// <summary>The address of the caller.</summary>
    /// <exception cref="InvalidOperationException">The current work has no caller with an address, such as a job.</exception>
    IPAddress Address => AddressOrNull ?? throw new InvalidOperationException("The current work has no caller with an IP address.");

    /// <summary>The address of the caller, or null where the current work has none, such as a job.</summary>
    IPAddress? AddressOrNull { get; }

    /// <summary>Whether the current work has a caller with an address.</summary>
    [MemberNotNullWhen(true, nameof(AddressOrNull))]
    bool HasAddress => AddressOrNull is not null;
}
