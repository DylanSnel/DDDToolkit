namespace DTS.DDD.EntityFramework.Outbox;

/// <summary>
/// One row per domain event, written by the same <c>SaveChanges</c> that persists the aggregate and
/// delivered later by <see cref="OutboxProcessor{TContext}"/>. Map it with
/// <c>modelBuilder.AddDomainEventOutbox()</c>.
/// </summary>
public sealed class OutboxMessage
{
    /// <summary>Equals the event's <c>EventId</c>; handlers use it for idempotency.</summary>
    public Guid Id { get; set; }

    /// <summary>The stable event name (<c>[DomainEventName]</c> or the class name).</summary>
    public string EventName { get; set; } = string.Empty;

    /// <summary>The System.Text.Json serialized event.</summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>
    /// The shape <see cref="Payload"/> was written in, from <c>[IntegrationEvent(Version = n)]</c> on the
    /// event type. 1 when the type says nothing, which is every event that never had to change shape.
    /// <para>
    /// The processor compares it with the version of the type registered under <see cref="EventName"/>
    /// today. When they differ it reads the row as the older shape and upcasts, so rows written before a
    /// deployment are still deliverable after it. See <c>IntegrationEventContractRegistry</c>.
    /// </para>
    /// </summary>
    public int Version { get; set; } = 1;

    /// <summary>When the event occurred (from the event itself).</summary>
    public DateTimeOffset OccurredAt { get; set; }

    /// <summary>CLR type name of the aggregate that raised the event.</summary>
    public string? AggregateType { get; set; }

    /// <summary>The aggregate's id as text.</summary>
    public string? AggregateId { get; set; }

    /// <summary>
    /// The W3C <c>traceparent</c> of the activity that was current when the save wrote the row, such as
    /// <c>00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01</c>. The processor starts the activity of the delivery
    /// as a child of this parent, so the handlers of the event show in the trace of the request that raised it.
    /// <see langword="null"/> when no activity was current, and on rows written before the column existed.
    /// </summary>
    public string? TraceParent { get; set; }

    /// <summary>When the row was written.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>When the handlers completed successfully; <see langword="null"/> while pending.</summary>
    public DateTimeOffset? ProcessedAt { get; set; }

    /// <summary>How often delivery was attempted.</summary>
    public int Attempts { get; set; }

    /// <summary>
    /// When the processor may try again after a failure, <see cref="Attempts"/> and
    /// <c>OutboxOptions.RetryDelay</c> after it; the processor does not load the row before then.
    /// <see langword="null"/> when the row is due now: it was never tried, it was delivered, or it used
    /// its last attempt, in which case resetting <see cref="Attempts"/> makes it due at once.
    /// </summary>
    public DateTimeOffset? NextAttemptAt { get; set; }

    /// <summary>The last failure, or <see langword="null"/>.</summary>
    public string? LastError { get; set; }

    /// <summary>
    /// The claim that holds the row's lease, or <see langword="null"/> when no processor holds it. A processor
    /// writes a new value for every batch it claims: the machine name, the process id and a Guid. The processor
    /// marks the row only while this column still holds its own value. <c>AddDomainEventOutbox</c> maps it as a
    /// concurrency token for that check.
    /// </summary>
    public string? LockedBy { get; set; }

    /// <summary>
    /// When the lease of <see cref="LockedBy"/> ends, <c>OutboxOptions.LeaseDuration</c> after the claim. Another
    /// processor may claim the row from this moment on. <see langword="null"/> when no processor holds the row.
    /// </summary>
    public DateTimeOffset? LockedUntil { get; set; }
}
