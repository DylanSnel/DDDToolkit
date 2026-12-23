namespace DTS.DDD.Access;

/// <summary>
/// Marks a request about the caller's own value alone. The access check refuses every other caller. The member marked
/// <see cref="OwnAttribute"/> holds that value, and no permission replaces it. <c>[Own]</c> on a member that the request
/// declares states <c>[OwnOnly]</c>, so <c>[OwnOnly]</c> is optional there. <c>[OwnOnly]</c> is required where the request
/// inherits the member from a base class that is no request of a module.
/// <code>
/// [OwnOnly]
/// public sealed record LeaveTenant([Own] SeatId Seat) : ITenantsRequest;
/// </code>
/// is <c>AccessRequirement.Own(request.Seat)</c>. The access check refuses every other caller with <c>Access.NotOwn</c>.
/// </summary>
/// <remarks>
/// <para>
/// When another caller may send the request with a permission, the request marks the member <see cref="OrOwnAttribute"/>
/// instead. The request names that permission on a marker or with <see cref="RequiresPermissionAttribute"/>.
/// </para>
/// <para>
/// A caller must meet <c>[OwnOnly]</c> and every other requirement attribute on the request
/// (<see cref="AccessRequirement.All"/>). The access check reads them in the order they are written.
/// </para>
/// <para><c>[OwnOnly]</c> on a request without a member marked <see cref="OwnAttribute"/> is DDD00085.</para>
/// <para>
/// <c>[OwnOnly]</c> reads a member of the request, so <c>[OwnOnly]</c> on the interface of a module is DDD00089.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class OwnOnlyAttribute : Attribute;
