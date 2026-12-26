using DTS.DDD.Abstractions.Access;
using DTS.DDD.Access;
using DTS.DDD.EntityFramework;
using Examples.Hosting;
using Examples.Webshop.Ordering.IntegrationEvents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Examples.Webshop.Ordering;

/// <summary>
/// Everything Ordering needs from the host, registered by Ordering: its context, its outbox and the
/// poller that empties it, and the policies it follows. The host calls <see cref="AddOrderingModule"/>
/// and learns nothing else about how Ordering stores its orders.
/// </summary>
public static class OrderingModule
{
    /// <summary>
    /// Registers Ordering. The host says where its tables live and where what it publishes goes; see
    /// <see cref="ModuleHost"/>. Ordering lives in the <c>ordering</c> schema of whichever database that
    /// is, or in an <c>ordering.db</c> of its own on SQLite.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <param name="host">The host's two decisions: the database, and the transport.</param>
    public static IServiceCollection AddOrderingModule(this IServiceCollection services, ModuleHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        // The context, and whatever has to happen before its first query: a SQLite file created from the
        // model, or migrations applied on start-up. On Supabase nothing has to: the export finds the context
        // by its [SupabaseMigrations] marker, and the host checks the migrations of every marked context with
        // one AddSupabaseMigrations().
        host.Database.AddContext<OrderingContext>(services, OrderingContext.Schema);

        // Who is asking, for the customer an order is placed in the name of. A host that knows its users, the
        // Supabase monolith with signed-in customers, says so with its ICurrentUserSource; everywhere else nobody
        // signs in, the current user is system work past every row access rule, and every order is a guest's.
        services.AddCurrentUser();

        // ShipElsewhere is the one request with an access check. The endpoints call the checks themselves, so
        // nothing goes in a pipeline. [Own] compares the order's owner, Order.PlacedBy, with the caller's sub claim,
        // because CustomerId is marked [UserId]. AddDDDToolkitEntityFramework below registers the owner reader.
        services.AddAccessChecks<IOrderingRequest>();

        // Ordering produces integration events, so it owns an outbox: what it publishes, as what, and
        // that it goes wherever the host sends it. It does not know which modules listen.
        services.AddDDDToolkitEntityFramework(options => options.UseOutbox<OrderingContext>(outbox =>
        {
            // Generated when the module compiles: every domain event under the name the outbox stores it
            // as, and the seam, every class in Application/<slice>/IntegrationEvents/Outbound/, one per
            // domain event that leaves. The translation lives there, next to the aggregate it publishes
            // for; this line only says that it happens. Nothing is found by reflection when it runs.
            outbox.AddOrderingIntegrationEvents();

            // In a monolith: the other modules in this process. In a service: a queue or a broker.
            host.Publish(outbox);

            // Sinks normally replace the in-process delegate. This asks for both: the local handler
            // (OrderLog) sees the domain events, the other modules see the contract.
            outbox.AlsoDispatchInProcess = true;

            // Delivers the events of up to four orders at the same time. The events of one order keep their order.
            outbox.DeliverInParallel(4);

            // Gives the delivered domain events to OrderScreens after each batch. The processor logs an exception of
            // OrderScreens. The messages stay delivered.
            outbox.Observe<OrderScreens>();
        }));

        // The handlers of Ordering's own domain events, OrderLog among them, for the in-process delivery
        // above. Generated when the module compiles: every INotificationHandler in it.
        services.AddOrderingHandlers();

        // What Ordering reads from the others: the contracts its handlers take. The inbox needs them to
        // turn a delivered message back into the record a handler asked for.
        services.AddDDDToolkitEntityFramework(options => options.MapIntegrationEvents(contracts => contracts.AddOrderingIntegrationEvents()));

        // Every policy in Application/<slice>/IntegrationEvents/Inbound/, each under Ordering's own
        // inbox. Catalog, Inventory and Payments publish without a reference to Ordering. The in-process
        // sink or the consumer of a broker hands each message to these handlers.
        services.AddModuleIntegrationEvents<OrderingContext>(module => module.AddOrderingIntegrationEvents());

        // Delivery happens on this poll, not at commit. Ordering's transaction has already committed by
        // then, which is exactly why a failing consumer cannot refuse an order.
        services.AddOutboxBackgroundService<OrderingContext>(pollingInterval: TimeSpan.FromSeconds(1));

        // Neither table shrinks by itself. A delivered outbox row is history after a week. An inbox row is
        // what turns a redelivery into a repeat, so it is kept for a month, far longer than any message
        // here can take to come back.
        services.AddDomainEventRetention<OrderingContext>(retention =>
        {
            retention.KeepOutboxFor = TimeSpan.FromDays(7);
            retention.KeepInboxFor = TimeSpan.FromDays(30);
        });

        // GraphQL, when the host serves it: Ordering's own source schema, for a Fusion gateway to compose.
        if (host.GraphQL is { } graphql)
        {
            graphql(services.AddOrderingSourceSchema());
        }

        return services;
    }
}
