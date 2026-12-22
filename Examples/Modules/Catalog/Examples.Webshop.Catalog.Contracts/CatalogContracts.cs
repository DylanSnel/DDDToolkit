using DTS.DDD.Abstractions.Attributes;

[assembly: Module("Catalog")]

namespace Examples.Webshop.Catalog.Contracts;

/// <summary>
/// A product was listed or repriced. Orders placed from now on are priced at <see cref="Price"/>.
/// </summary>
/// <remarks>
/// The contract holds an amount and a currency in place of the shared kernel's <c>Money</c>. A change of <c>Money</c>
/// then does not change the message, so a deployed consumer still reads both fields.
/// </remarks>
[IntegrationEvent]
public sealed record ProductPricedV1(string Sku, decimal Price, string Currency);
