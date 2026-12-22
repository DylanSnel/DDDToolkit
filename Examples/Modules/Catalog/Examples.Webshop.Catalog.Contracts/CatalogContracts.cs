using DTS.DDD.Abstractions.Attributes;

[assembly: Module("Catalog")]

namespace Examples.Webshop.Catalog.Contracts;

/// <summary>
/// A product was listed or repriced. Orders placed from now on are priced at <see cref="Price"/>.
/// </summary>
/// <remarks>
/// The price travels as an amount and a currency rather than as the shared kernel's <c>Money</c>. A
/// message outlives the code that wrote it, and a consumer that deployed against these two fields
/// keeps reading them whatever happens to <c>Money</c> later.
/// </remarks>
[IntegrationEvent]
public sealed record ProductPricedV1(string Sku, decimal Price, string Currency);
