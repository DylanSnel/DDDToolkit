using DTS.DDD.EntityFramework.Outbox;
using Microsoft.Extensions.Logging;

namespace Examples.Webshop.Ordering.Infrastructure.Outbox;

/// <summary>
/// An outbox observer. The processor calls it after a batch saved its marks, with the domain events that the batch
/// delivered. An application pushes these orders to the screens that show them. The sample writes a log line instead.
/// </summary>
/// <remarks>
/// <c>DeliverInParallel(4)</c> in <c>OrderingModule</c> calls the observer for up to four orders at the same time. The class
/// keeps no state, so the calls do not share data.
/// </remarks>
public sealed class OrderScreens(ILogger<OrderScreens> logger) : IOutboxObserver
{
    public Task ObserveAsync(IReadOnlyList<ObservedEvent> events, CancellationToken cancellationToken = default)
    {
        foreach (var order in events.Select(observed => observed.AggregateId).Distinct())
        {
            logger.LogInformation("Order {OrderId} changed. A screen that shows the order reads it again.", order);
        }

        return Task.CompletedTask;
    }
}
