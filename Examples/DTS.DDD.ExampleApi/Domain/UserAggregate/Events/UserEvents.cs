using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.BaseTypes;
using DTS.DDD.ExampleApi.Domain.UserAggregate.ValueObjects;
using DTS.DDD.ExampleLibrary.Common.ValueObjects;

namespace DTS.DDD.ExampleApi.Domain.UserAggregate.Events;

// EmailAddress carries [MaskEmail], so ToString() prints Email = j***@gmail.com without an attribute on the member.
[DomainEventName("user.created")]
public sealed partial record UserCreated(UserId UserId, EmailAddress? Email = null) : DomainEvent;

[DomainEventName("user.order-placed")]
public sealed record OrderPlaced(UserId UserId, OrderId OrderId) : DomainEvent;
