using DTS.DDD.Interfaces;

namespace DTS.DDD.EntityFramework.Outbox;

/// <summary>
/// Receives the domain events of the outbox messages that a batch of <see cref="OutboxProcessor{TContext}"/>
/// delivered. Register an observer with <c>outbox.Observe&lt;TObserver&gt;()</c>.
/// <para>
/// The processor calls each observer once per batch, after the batch has saved the "processed" mark of every
/// message in the list. The list holds the domain events in delivery order, also events that
/// the integration event map does not publish. An observer runs after the sinks and the in-process dispatch.
/// With <c>OutboxOptions.DeliverInParallel</c> the processor delivers one message of a key at a time. The processor
/// then calls each observer with one event. The processor calls the observers for different keys at the same time.
/// A singleton observer must be thread-safe. The next message of a key starts after the observers of the previous
/// message return.
/// </para>
/// <para>
/// The processor logs an exception that an observer throws and calls the next observer. The messages stay delivered
/// and get no new attempt. Use an observer for work that may be lost, such as a push to the screens that are open.
/// Use a sink for work that must reach its receiver.
/// </para>
/// </summary>
public interface IOutboxObserver
{
    /// <summary>Handles the domain events that one batch delivered. <paramref name="events"/> is never empty.</summary>
    Task ObserveAsync(IReadOnlyList<ObservedEvent> events, CancellationToken cancellationToken = default);
}

/// <summary>A domain event that the outbox delivered, with the aggregate that raised it.</summary>
/// <param name="MessageId">The id of the outbox message, which is the event's <c>EventId</c>.</param>
/// <param name="Event">The domain event, read from the message's payload.</param>
/// <param name="AggregateType">The CLR type name of the aggregate that raised the event, or <see langword="null"/>.</param>
/// <param name="AggregateId">The aggregate's id as text, or <see langword="null"/>.</param>
public sealed record ObservedEvent(Guid MessageId, IDomainEvent Event, string? AggregateType, string? AggregateId);
