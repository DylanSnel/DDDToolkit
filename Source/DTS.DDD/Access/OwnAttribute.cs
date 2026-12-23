namespace DTS.DDD.Access;

/// <summary>
/// Marks the member of a request that names the caller's own. The access check lets only the caller through whose own
/// value it is. On a member that the request declares, <c>[Own]</c> states <see cref="OwnOnlyAttribute"/>, so
/// <c>[OwnOnly]</c> on the request is optional.
/// <code>
/// public sealed record LeaveTenant([Own] SeatId Seat) : ITenantsRequest;   // AccessRequirement.Own(request.Seat)
/// </code>
/// </summary>
/// <remarks>
/// The member is of a type something says the caller's own of (<see cref="IOwnedByCurrentUser{TValue}"/>), as for
/// <see cref="OrOwnAttribute"/>; on another it is DDD00086. Twice on one request, beside <see cref="OrOwnAttribute"/>
/// on the same member, or on a member inherited from a base class that is no request of a module, without
/// <see cref="OwnOnlyAttribute"/>, it is DDD00085. A request that derives from a request with <c>[Own]</c> keeps that requirement. It goes on a positional parameter of a record as it is, or on a property, and
/// <c>[property: Own]</c> is read as well.
/// </remarks>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property, Inherited = false)]
public sealed class OwnAttribute : Attribute;
