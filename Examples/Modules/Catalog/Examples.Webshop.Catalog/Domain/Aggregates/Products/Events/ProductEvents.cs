using DTS.DDD.BaseTypes;
using DTS.DDD.Interfaces;
using Examples.Webshop.SharedKernel;

namespace Examples.Webshop.Catalog.Domain.Products;

/// <summary>An event that sets the price of a product. Catalog publishes the event as <c>ProductPricedV1</c>.</summary>
public interface IProductPriceEvent : IDomainEvent
{
    /// <summary>The SKU of the product.</summary>
    string Sku { get; }

    /// <summary>The price from now on.</summary>
    Money Price { get; }
}

/// <summary>A product was added to the catalog.</summary>
public sealed record ProductListed(ProductId ProductId, string Sku, string Name, Money Price) : DomainEvent, IProductPriceEvent;

/// <summary>A product was repriced.</summary>
public sealed record ProductPriceChanged(ProductId ProductId, string Sku, Money Price) : DomainEvent, IProductPriceEvent;
