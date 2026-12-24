# The outbox publishes one domain event as several contracts

- Date: 2026-12-24
- Status: Accepted
- Decided by: the owner decided that the core supports several contracts per domain event. The message id was chosen
  while building it.
- Design: None

## Context

An `IntegrationEventMap` held one contract per domain event type, and a second mapping threw at start-up. Two consuming
modules can need different fields of one event. For example, Inventory needs the lines of a placed order, and Payments
needs the amount to charge. An application that wanted two contracts had to raise a second domain event in a handler.
The inbox and a broker that removes duplicates key on `MessageId`, which was the `EventId` of the domain event.

## Decision

- A domain event type has one entry per contract in `IntegrationEventMap`. The application writes one
  `IOutboundIntegrationEvent<TDomainEvent, TContract>` class per contract.
- An event with one contract keeps its `EventId` as `MessageId`.
- Each of several contracts gets a `MessageId` from `IntegrationEventMessageId.For`. The id is a version 8 `Guid` from
  the SHA-256 hash of the `EventId` and the published name of the contract.
- The published names of the contracts of one event must differ. A second mapping to the same name throws at start-up.
- A contract that fails does not stop the other contracts. The outbox row is retried, and every contract is published
  again with the same `MessageId`.
- `ConvertAsync`, `TryDescribeContract` and `TryConvert` throw for an event with several contracts. `ConvertAllAsync`
  returns every contract.

## Alternatives

- A second domain event for the second contract. The aggregate or a handler then raises an event that describes no
  change in the domain, and the application needs in-process dispatch to raise it.
- One contract with the fields of every consumer. Each consumer then receives data that it does not need, such as the
  address of a customer.
- The `EventId` as `MessageId` of every contract. A consumer that handles two contracts of one event would skip the
  second one, because its inbox already holds the id.
- A name-based `Guid` of version 5. Version 5 requires SHA-1, which is no longer a safe hash. .NET 10 has no method that
  creates a version 5 `Guid`, so that option saves no code either.

## Consequences

- A module can publish a small contract for each consumer.
- Consumers store the `MessageId` in their inbox. After a change to the calculation, a consumer applies a retried
  message a second time. Such a change needs a breaking release.
- A second contract for an event that had one changes the `MessageId` of the first contract. A consumer
  can apply a message twice when the outbox retries its row during that deployment.
- When one contract fails, the retry also delivers the contracts that succeeded a second time. The inbox skips those
  messages.
