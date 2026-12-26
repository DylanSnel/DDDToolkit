using DTS.DDD.Interfaces;

namespace DTS.DDD.EntityFramework.Integration;

/// <summary>
/// What one domain event becomes when it leaves this module: the outbound counterpart of
/// <see cref="IIntegrationEventHandler{TContract}"/>. Implement it in the module that raises the event,
/// once per contract it publishes. The generated <c>outbox.Add{Module}IntegrationEvents()</c> registers it on
/// the outbox; by hand, it is <c>outbox.PublishWith&lt;TDomainEvent, TContract&gt;(...)</c>.
/// <code>
/// public sealed class PublishOrderPlaced : IOutboundIntegrationEvent&lt;OrderPlaced, OrderPlacedV2&gt;
/// {
///     public ValueTask&lt;OrderPlacedV2?&gt; CreateAsync(OrderPlaced placed, CancellationToken cancellationToken)
///         =&gt; new(new OrderPlacedV2(placed.OrderId.Value, placed.Total.Amount, placed.Total.Currency));
/// }
/// </code>
/// <para>
/// It is a class, rather than the lambda <c>outbox.PublishAs</c> takes, for two reasons. The translation
/// is application code and belongs next to the aggregate it publishes for, not in the module's
/// registration. And a class can take services: it is taken from the scope the outbox processor runs
/// in when it is registered there, and otherwise constructed with its constructor services injected, so
/// it can read the module's own <c>DbContext</c> to add what the event does not carry.
/// </para>
/// <para>
/// <b>It runs at delivery, not at save.</b> Whatever it reads is the state when the processor gets to
/// the row, which may be later than the event, and a retry reads it again. Anything the contract needs
/// to be correct, such as a price or an address, belongs in the domain event. Read only what is stable
/// or cosmetic, such as a product's name, and never write: with
/// <see cref="Options.OutboxOptions.DeliverInTransaction"/> a write would commit together with the mark
/// that says the message went out.
/// </para>
/// <para>
/// <b>It is the outbox's own work.</b> Where the host requires an explicit current user
/// (<see cref="DTS.DDD.Access.CurrentUserServiceCollectionExtensions.RequireExplicitCurrentUser"/>), it runs inside the
/// processor's <c>CurrentUserSnapshot.System</c>, which under row level security reads past every policy: read only rows
/// the event's own module may publish, such as the aggregate the event is about.
/// </para>
/// <para>
/// <b>One domain event can become several contracts.</b> Write one class per contract. Each contract needs a published
/// name of its own, and goes out as a message with its own id.
/// </para>
/// <para>
/// Returning <see langword="null"/> drops that one occurrence. Throwing fails the delivery like a
/// failing sink does: the row records the error and is retried.
/// </para>
/// </summary>
/// <typeparam name="TDomainEvent">The domain event this module raises.</typeparam>
/// <typeparam name="TContract">The published contract it goes out as.</typeparam>
public interface IOutboundIntegrationEvent<in TDomainEvent, TContract>
    where TDomainEvent : IDomainEvent
    where TContract : class
{
    /// <summary>Creates the contract to publish for <paramref name="domainEvent"/>, or <see langword="null"/> to publish nothing for it.</summary>
    /// <param name="domainEvent">The event, read back from the outbox row.</param>
    /// <param name="cancellationToken">Cancels the delivery.</param>
    ValueTask<TContract?> CreateAsync(TDomainEvent domainEvent, CancellationToken cancellationToken);
}

/// <summary>
/// Creates one contract for several domain events that share the interface <typeparamref name="TShared"/>. The class
/// writes one <c>CreateAsync</c> that takes <typeparamref name="TShared"/>, and lists
/// <c>IOutboundIntegrationEvent&lt;TDomainEvent, TShared, TContract&gt;</c> once per domain event:
/// <code>
/// public interface IProductPriceEvent : IDomainEvent
/// {
///     string Sku { get; }
///     Money Price { get; }
/// }
///
/// public sealed class PublishProductPrice
///     : IOutboundIntegrationEvent&lt;ProductListed, IProductPriceEvent, ProductPricedV1&gt;,
///       IOutboundIntegrationEvent&lt;ProductPriceChanged, IProductPriceEvent, ProductPricedV1&gt;
/// {
///     public ValueTask&lt;ProductPricedV1?&gt; CreateAsync(IProductPriceEvent priced, CancellationToken cancellationToken)
///         =&gt; new(new ProductPricedV1(priced.Sku, priced.Price.Amount, priced.Price.Currency));
/// }
/// </code>
/// <para>
/// Only the listed domain events become <typeparamref name="TContract"/>. Another domain event that implements
/// <typeparamref name="TShared"/> needs its own line. The generated <c>outbox.Add{Module}IntegrationEvents()</c>
/// registers the class once for each listed event, as it does for <see cref="IOutboundIntegrationEvent{TDomainEvent, TContract}"/>.
/// </para>
/// </summary>
/// <typeparam name="TDomainEvent">The domain event this module raises.</typeparam>
/// <typeparam name="TShared">The interface that the listed domain events implement, with the members the contract needs.</typeparam>
/// <typeparam name="TContract">The contract that the outbox publishes for the listed domain events.</typeparam>
public interface IOutboundIntegrationEvent<in TDomainEvent, in TShared, TContract> : IOutboundIntegrationEvent<TDomainEvent, TContract>
    where TDomainEvent : TShared
    where TShared : IDomainEvent
    where TContract : class
{
    /// <summary>Creates the contract to publish for <paramref name="domainEvent"/>, or <see langword="null"/> to publish nothing for it.</summary>
    /// <param name="domainEvent">The event, read back from the outbox row.</param>
    /// <param name="cancellationToken">Cancels the delivery.</param>
    ValueTask<TContract?> CreateAsync(TShared domainEvent, CancellationToken cancellationToken);

    ValueTask<TContract?> IOutboundIntegrationEvent<TDomainEvent, TContract>.CreateAsync(TDomainEvent domainEvent, CancellationToken cancellationToken)
        => CreateAsync((TShared)domainEvent, cancellationToken);
}
