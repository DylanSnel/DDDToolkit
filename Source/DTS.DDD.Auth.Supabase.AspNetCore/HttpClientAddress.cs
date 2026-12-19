using System.Net;
using DTS.DDD.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace DTS.DDD.Auth.Supabase.AspNetCore;

/// <summary>
/// The address of the caller of the current HTTP request, from <see cref="ConnectionInfo.RemoteIpAddress"/>. Behind a
/// proxy, the host runs <c>UseForwardedHeaders</c> before the request reaches the mediator.
/// </summary>
internal sealed class HttpClientAddress(IHttpContextAccessor requests) : IClientAddress
{
    public IPAddress? AddressOrNull => requests.HttpContext?.Connection.RemoteIpAddress;
}
