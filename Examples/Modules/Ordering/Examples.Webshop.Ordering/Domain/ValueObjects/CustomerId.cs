using DTS.DDD.Abstractions.Attributes;

namespace Examples.Webshop.Ordering.Domain.ValueObjects;

/// <summary>
/// Who placed an order: the id the identity provider gave a signed-in user, <c>sub</c> in their token.
/// </summary>
/// <remarks>
/// Ordering keeps no customers. The id is the identity provider's, and this type keeps it apart from every other
/// <see cref="Guid"/> in the module, as <c>OrderId</c> does for orders. <c>[UserId]</c> makes the generator write
/// <c>user.CustomerIdOrNull</c> and <c>user.CustomerId</c> on <c>ICurrentUser</c>. <c>[Own]</c> and
/// <c>[Owner]</c> compare a <see cref="CustomerId"/> with the <c>sub</c> claim with no <c>AddOwnedByCurrentUser</c> call.
/// </remarks>
[EntityId<Guid>, UserId]
public readonly partial record struct CustomerId;
