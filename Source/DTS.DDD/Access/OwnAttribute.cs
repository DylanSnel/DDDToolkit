namespace DTS.DDD.Access;

/// <summary>
/// Marks the member of a request that names the caller's own. The access check refuses every caller whose own value
/// differs from the value of the member. On a member that the request declares, <c>[Own]</c> states
/// <see cref="OwnOnlyAttribute"/>, so <c>[OwnOnly]</c> on the request is optional.
/// <code>
/// public sealed record LeaveTenant([Own] SeatId Seat) : ITenantsRequest;   // AccessRequirement.Own(request.Seat)
/// </code>
/// </summary>
/// <remarks>
/// <para>
/// An <see cref="IOwnedByCurrentUser{TValue}"/> says what the caller's own value of the member's type is, as for
/// <see cref="OrOwnAttribute"/>. A member of another type is DDD00086.
/// </para>
/// <para>DDD00085 reports <c>[Own]</c> in these cases:</para>
/// <list type="bullet">
/// <item><description>Two members of one request carry <c>[Own]</c>.</description></item>
/// <item><description>One member carries <c>[Own]</c> and <see cref="OrOwnAttribute"/>.</description></item>
/// <item><description>The request inherits the member from a base class that is no request of a module, and the request has
/// another requirement and no <see cref="OwnOnlyAttribute"/>.</description></item>
/// </list>
/// <para>A request that derives from a request with <c>[Own]</c> keeps that requirement.</para>
/// <para>
/// <c>[Own]</c> goes on a positional parameter of a record or on a property. The generator also reads <c>[property: Own]</c>.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property, Inherited = false)]
public sealed class OwnAttribute : Attribute;
