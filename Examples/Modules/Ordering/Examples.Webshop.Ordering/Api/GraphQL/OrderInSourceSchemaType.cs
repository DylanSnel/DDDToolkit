using DTS.DDD.HotChocolate.Attributes;
using HotChocolate;
using HotChocolate.Types;

namespace Examples.Webshop.Ordering.Api.GraphQL;

/// <summary>
/// The number of items of an <see cref="Order"/>, a field of Ordering's source schema alone.
/// </summary>
/// <remarks>
/// The monoliths compose the source schema, so their clients list orders with <c>itemCount</c>. The storefront services add
/// Ordering's types to a schema of their own, which does not have the field. <c>AddOrderingTypes()</c> registers this class
/// in both schemas, and <c>AddDDDToolkitTypes()</c> removes its field from a schema with another name.
/// </remarks>
[GraphQLSchema(OrderingGraphQL.SourceSchemaName)]
[ObjectType<Order>]
public static partial class OrderInSourceSchemaType
{
    /// <summary>The quantities of the lines together.</summary>
    public static int GetItemCount([Parent] Order order) => order.Lines.Sum(line => line.Quantity);
}
