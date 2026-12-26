using DTS.DDD.BaseTypes;
using DTS.DDD.EntityFramework.Integration;
using Examples.Webshop.Catalog.Contracts;
using Examples.Webshop.SharedKernel;

namespace Examples.Webshop.Ordering.Application.CatalogPrices;

/// <summary>
/// Adds a product to Ordering's price list when Catalog lists it, and updates its price when Catalog reprices it. Adds a
/// <see cref="CatalogPriceChange"/> for each price.
/// </summary>
/// <remarks>
/// A broker can deliver two prices of one product in the wrong order. <c>Reprice</c> compares
/// <see cref="IntegrationEventMessage.OccurredAt"/>, so the newest price stays. The handler calls no
/// <c>SaveChanges</c>. The inbox saves both changes in one transaction with the row that marks the message as applied.
/// </remarks>
[IntegrationEventConsumer("ordering.price-list")]
public sealed class RecordPrice(OrderingContext context) : IIntegrationEventHandler<ProductPricedV1>
{
    public async Task HandleAsync(ProductPricedV1 contract, IntegrationEventMessage message, CancellationToken cancellationToken)
    {
        var price = new Money(contract.Price, contract.Currency);
        context.CatalogPriceChanges.Add(new CatalogPriceChange(message.MessageId, contract.Sku, price, message.OccurredAt));

        var current = await context.CatalogPrices.FindAsync([contract.Sku], cancellationToken);
        if (current is null)
        {
            context.CatalogPrices.Add(new CatalogPrice(contract.Sku, price, message.OccurredAt));
        }
        else
        {
            current.Reprice(price, message.OccurredAt);
        }
    }
}
