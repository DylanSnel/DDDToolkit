using Examples.Webshop.Ordering.Contracts;
using Examples.Webshop.Shipping.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Examples.Webshop.Ordering.Shipping;

/// <summary>The shipments of one order, read from the table of Shipping.</summary>
public static class OrderShipmentsEndpoints
{
    public static IEndpointRouteBuilder MapOrderShipmentsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/orders/{order:guid}/shipments", async (Guid order, ShippingContext shipping, CancellationToken cancellationToken) =>
        {
            var id = (OrderId)order;
            return await shipping.Shipments
                .Where(shipment => shipment.Order == id)
                .Select(shipment => new { id = shipment.Id.ToString(), shipment.Destination, shipment.ConfirmedAt })
                .ToListAsync(cancellationToken);
        });

        return app;
    }
}
