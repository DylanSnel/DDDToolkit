using DTS.DDD.EntityFramework.Integration;
using Examples.Webshop.Ordering.Contracts;

namespace Examples.Webshop.Ordering.Application.Orders;

/// <summary>Creates the <see cref="PaymentRequestedV1"/> with the amount that Payments charges for a placed order.</summary>
/// <remarks>
/// <see cref="PublishOrderPlaced"/> creates another contract from the same <see cref="OrderPlaced"/>. The outbox publishes
/// both, each as a message with an id of its own.
/// </remarks>
public sealed class PublishPaymentRequested : IOutboundIntegrationEvent<OrderPlaced, PaymentRequestedV1>
{
    public ValueTask<PaymentRequestedV1?> CreateAsync(OrderPlaced placed, CancellationToken cancellationToken)
        => new(new PaymentRequestedV1(placed.OrderId, placed.Total.Amount, placed.Total.Currency));
}
