namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Marks a stored property or field that an API leaves out by convention. A request already names the value in
/// another way, such as the tenant in the <c>Tenant</c> header. Board's <c>TenantId</c> is an example:
/// <code>
/// public sealed partial class Board
/// {
///     [NotInSchema] public TenantId TenantId { get; private set; }
/// }
/// </code>
/// On an attribute class, the mark applies to every member that carries that attribute. Tenancy marks its
/// <c>[OfTenant]</c> this way, so the tenant id of every tenant-owned class stays out of the schema:
/// <code>
/// [NotInSchema]
/// public sealed class OfTenantAttribute : Attribute;
/// </code>
/// </summary>
/// <remarks>
/// <para>
/// The member is stored and mapped as any other. <see cref="InternalAttribute"/> marks a member that is never stored
/// or serialized, and <see cref="BookkeepingAttribute"/> marks a member that a package keeps for its own work.
/// </para>
/// <para>
/// <c>DTS.DDD.HotChocolate</c> leaves the member out of a type that binds its fields by convention. A type that lists
/// the member with <c>BindFieldsExplicitly()</c> keeps it, and so does a field with a resolver of its own.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Class, Inherited = true)]
public sealed class NotInSchemaAttribute : Attribute;
