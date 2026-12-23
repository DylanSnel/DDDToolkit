using DTS.DDD.Abstractions.Access;
using DTS.DDD.Abstractions.Attributes;
using Examples.Webshop.SharedKernel;

namespace Examples.Webshop.Ordering.Application.CatalogPrices;

/// <summary>
/// One price that Catalog set for a SKU. <c>RecordPrice</c> adds a row for each message, and
/// <c>KeepRows</c> in <c>OrderingContext</c> marks the table as a table that only grows.
/// </summary>
/// <remarks>
/// <see cref="CatalogPrice"/> has the current price of a SKU. This table has the earlier prices too.
/// </remarks>
public sealed class CatalogPriceChange
{
    public CatalogPriceChange(Guid id, string sku, Money price, DateTimeOffset pricedAt)
    {
        Id = id;
        Sku = sku;
        Price = price;
        PricedAt = pricedAt;
    }

    // For Entity Framework, which materialises the row without the constructor above.
    private CatalogPriceChange()
    {
        Price = Money.Zero();
    }

    /// <summary>The id of the message that brought the price.</summary>
    public Guid Id { get; private set; }

    public string Sku { get; private set; } = string.Empty;

    public Money Price { get; private set; }

    /// <summary>When Catalog set this price.</summary>
    public DateTimeOffset PricedAt { get; private set; }
}

/// <summary>
/// A signed-in customer reads the earlier prices of a product, and a guest reads none. No rule lets a caller add a
/// row, so only system work adds one.
/// </summary>
[RowAccess<CatalogPriceChange>(RowOperations.Read)]
public static partial class SignedInCustomersReadEarlierPrices
{
    public static bool Allows(CatalogPriceChange change, IRowUser user) => user.IsAuthenticated;
}
