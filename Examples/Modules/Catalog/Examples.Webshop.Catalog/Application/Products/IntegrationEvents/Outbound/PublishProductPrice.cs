using DTS.DDD.EntityFramework.Integration;
using Examples.Webshop.Catalog.Contracts;

namespace Examples.Webshop.Catalog.Application.Products;

/// <summary>Creates a <see cref="ProductPricedV1"/> from a <see cref="ProductListed"/> or a <see cref="ProductPriceChanged"/>.</summary>
/// <remarks>
/// Both domain events implement <see cref="IProductPriceEvent"/>, so one method creates the contract for both. The
/// domain events carry a <c>Money</c>, and Catalog can change their fields in any release.
/// <see cref="ProductPricedV1"/> has plain fields that stay the same until Catalog publishes a V2. The outbox runs this
/// class at delivery, so the stored row holds the domain event.
/// </remarks>
public sealed class PublishProductPrice
    : IOutboundIntegrationEvent<ProductListed, IProductPriceEvent, ProductPricedV1>,
      IOutboundIntegrationEvent<ProductPriceChanged, IProductPriceEvent, ProductPricedV1>
{
    public ValueTask<ProductPricedV1?> CreateAsync(IProductPriceEvent priced, CancellationToken cancellationToken)
        => new(new ProductPricedV1(priced.Sku, priced.Price.Amount, priced.Price.Currency));
}
