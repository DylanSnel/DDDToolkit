using DTS.DDD.EntityFramework.Options;

namespace DTS.DDD.Analyzers.Tests.Integrations;

/// <summary>
/// DTS.DDD.EntityFramework.Analyzers' integration event registration: the three
/// <c>Add{Module}IntegrationEvents()</c> methods, with every name and version the run-time registration
/// would otherwise read off attributes written out as literals.
/// </summary>
public partial class IntegrationEventsGeneratorTests
{
    private const string Hint = "IntegrationEventExtensions";
    private const string Services = "global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions";

    private const string Contracts =
        """
        using DTS.DDD.Abstractions.Attributes;

        namespace Billing.Contracts;

        [IntegrationEvent("billing.invoice-raised", Version = 2)]
        public sealed record InvoiceRaisedV2(string InvoiceId);
        """;

    private const string Module =
        """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using Billing.Contracts;
        using DTS.DDD.Abstractions.Attributes;
        using DTS.DDD.BaseTypes;
        using DTS.DDD.EntityFramework.Integration;

        namespace Sales;

        [DomainEventName("sales.order-placed")]
        public sealed record OrderPlaced(string OrderId) : DomainEvent;

        public sealed record OrderShipped(string OrderId) : DomainEvent;

        [IntegrationEvent("sales.order-placed", Version = 1)]
        public sealed record OrderPlacedV1(string OrderId);

        public sealed class PublishOrderPlaced : IOutboundIntegrationEvent<OrderPlaced, OrderPlacedV1>
        {
            public ValueTask<OrderPlacedV1?> CreateAsync(OrderPlaced placed, CancellationToken cancellationToken)
                => new(new OrderPlacedV1(placed.OrderId));
        }

        public sealed class Clock;

        [IntegrationEventConsumer("sales.invoices")]
        public sealed class RecordInvoice(Clock clock, IServiceProvider services, string? note = null) : IIntegrationEventHandler<InvoiceRaisedV2>
        {
            public Task HandleAsync(InvoiceRaisedV2 contract, IntegrationEventMessage message, CancellationToken cancellationToken = default)
                => Task.CompletedTask;
        }

        public static class Outer
        {
            public sealed class Audit : IIntegrationEventHandler<OrderPlacedV1>
            {
                public Task HandleAsync(OrderPlacedV1 contract, IntegrationEventMessage message, CancellationToken cancellationToken = default)
                    => Task.CompletedTask;
            }
        }
        """;

    private static GeneratorRunOutcome Run(string source, bool withContracts = true)
    {
        var host = GeneratorTestHost.Create(source).WithEntityFrameworkRuntime().WithModule("Sales");
        if (withContracts)
        {
            host = host.WithReferencedAssembly(Contracts, "Billing.Contracts");
        }

        return host.RunCoreAnd(GeneratorTestHost.EntityFrameworkGenerators());
    }

    [Fact]
    public void The_outbox_registration_names_every_domain_event_and_every_outbound_class()
    {
        var result = Run(Module);

        result.ShouldCompile();
        result.ShouldContain(Hint, "public static global::DTS.DDD.EntityFramework.Options.OutboxOptions AddSalesIntegrationEvents(this global::DTS.DDD.EntityFramework.Options.OutboxOptions outbox)");
        result.ShouldContain(Hint, "outbox.RegisterEvent<global::Sales.OrderPlaced>(\"sales.order-placed\", 1);", "[DomainEventName] is the stored name");
        result.ShouldContain(Hint, "outbox.RegisterEvent<global::Sales.OrderShipped>(\"order-shipped\", 1);", "without it the convention names it, as at run time");
        result.ShouldContain(
            Hint,
            "outbox.PublishWith<global::Sales.OrderPlaced, global::Sales.OrderPlacedV1>(\"sales.order-placed\", 1, static services => new global::Sales.PublishOrderPlaced());");
    }

    [Fact]
    public void The_handler_registration_writes_out_the_consumer_the_contract_and_the_constructor()
    {
        var result = Run(Module);

        result.ShouldCompile();
        result.ShouldContain(Hint, "contracts.Register<global::Billing.Contracts.InvoiceRaisedV2>(\"billing.invoice-raised\", 2);", "a contract from another assembly is read through metadata");
        result.ShouldContain(
            Hint,
            "module.Handle<global::Billing.Contracts.InvoiceRaisedV2, global::Sales.RecordInvoice>(\"billing.invoice-raised\", \"sales.invoices\", " +
            $"static services => new global::Sales.RecordInvoice({Services}.GetRequiredService<global::Sales.Clock>(services), services, {Services}.GetService<string>(services)));");
        result.ShouldContain(
            Hint,
            "module.Handle<global::Sales.OrderPlacedV1, global::Sales.Outer.Audit>(\"sales.order-placed\", \"Sales.Outer+Audit\", static services => new global::Sales.Outer.Audit());",
            "with no [IntegrationEventConsumer] the consumer name is the CLR full name, nested types and all");
    }

    [Fact]
    public void Running_the_generated_outbox_registration_fills_the_registries_without_reading_an_attribute()
    {
        var result = Run(Module);
        result.ShouldCompile();

        var emitted = result.Emit();
        var extensions = emitted.Assembly.GetType(GeneratorTestHost.DefaultAssemblyName + ".IntegrationEvents.IntegrationEventExtensions")!;
        var register = extensions.GetMethods().Single(method => method.Name == "AddSalesIntegrationEvents" && method.GetParameters()[0].ParameterType == typeof(OutboxOptions));

        var outbox = new OutboxOptions();
        register.Invoke(null, [outbox]);

        var placed = emitted.Assembly.GetType("Sales.OrderPlaced")!;
        outbox.EventTypes.TryDescribe(placed, out var name, out var version).Should().BeTrue();
        name.Should().Be("sales.order-placed");
        version.Should().Be(1);

        outbox.IntegrationEvents.TryDescribeContract(placed, out var contract, out var contractVersion).Should().BeTrue();
        contract.Should().Be("sales.order-placed");
        contractVersion.Should().Be(1);
    }

    [Fact]
    public void A_class_it_cannot_construct_is_reported_and_left_out()
    {
        var result = Run(
            """
            using System.Threading;
            using System.Threading.Tasks;
            using DTS.DDD.BaseTypes;
            using DTS.DDD.EntityFramework.Integration;

            namespace Sales;

            public sealed record OrderPlacedV1(string OrderId);

            public sealed class Undecided : IIntegrationEventHandler<OrderPlacedV1>
            {
                public Undecided(string first) { }

                public Undecided(int second) { }

                public Task HandleAsync(OrderPlacedV1 contract, IntegrationEventMessage message, CancellationToken cancellationToken = default)
                    => Task.CompletedTask;
            }
            """,
            withContracts: false);

        result.ShouldCompile();
        result.ShouldHaveDiagnostic("DDD00033", "Undecided").GetMessage().Should().Contain("more than one constructor");
        result.ShouldNotContain(Hint, "Undecided");
    }

    [Fact]
    public void Nothing_is_generated_without_DDDToolkit_EntityFramework()
    {
        var result = GeneratorTestHost.Create(Module.Replace("using DTS.DDD.EntityFramework.Integration;", string.Empty))
            .WithEntityFramework()
            .WithModule("Sales")
            .RunCoreAnd(GeneratorTestHost.EntityFrameworkGenerators());

        result.GeneratedSources.Should().NotContain(source => source.HintName.Contains(Hint));
    }

    // ------------------------------------------------------------------ a module in layers

    /// <summary>A module's domain project, without Entity Framework: two events, one with a pinned name.</summary>
    private const string SalesDomain =
        """
        using DTS.DDD.Abstractions.Attributes;
        using DTS.DDD.BaseTypes;

        [assembly: Module("Sales")]

        namespace Sales.Domain;

        public sealed record OrderPlaced(string OrderId) : DomainEvent;

        [DomainEventName("sales.order-sent")]
        public sealed record OrderShipped(string OrderId) : DomainEvent;

        public abstract record OrderEvent : DomainEvent;

        public sealed record Wrapped<T>(T Value) : DomainEvent;
        """;

    private const string ModuleAttribute = "[assembly: DTS.DDD.Abstractions.Attributes.Module(\"Sales\")]";

    /// <summary>A project of the module that holds the outbox: it references Entity Framework and declares no events.</summary>
    private static GeneratorTestHost Infrastructure(bool module = true, string source = "namespace Sales.Infrastructure;\n\npublic static class Nothing;")
    {
        var host = GeneratorTestHost.Create(source, "Infrastructure.cs").WithAssemblyName("Sales.Infrastructure").WithModule("Sales");
        return module ? host.WithSource(ModuleAttribute, "Module.cs") : host;
    }

    [Fact]
    public void Domain_events_of_the_modules_project_without_Entity_Framework_are_registered_under_their_names()
    {
        var result = Infrastructure()
            .WithReferencedAssembly(SalesDomain, "Sales.Domain")
            .WithEntityFrameworkRuntime()
            .RunCoreAnd(GeneratorTestHost.EntityFrameworkGenerators());

        result.ShouldCompile();
        result.ReportedDiagnostics.Should().BeEmpty();
        result.ShouldContain(Hint, "outbox.RegisterEvent<global::Sales.Domain.OrderPlaced>(\"sales.order-placed\", 1);", "the declaring project's module names it, as its own registration would");
        result.ShouldContain(Hint, "outbox.RegisterEvent<global::Sales.Domain.OrderShipped>(\"sales.order-sent\", 1);", "[DomainEventName] is read through metadata");
        result.ShouldNotContain(Hint, "OrderEvent", "an abstract event is never stored as itself");
        result.ShouldNotContain(Hint, "Wrapped", "a generic event has no one name");
    }

    [Fact]
    public void Events_of_another_modules_project_are_not()
    {
        var result = Infrastructure()
            .WithReferencedAssembly(SalesDomain.Replace("Module(\"Sales\")", "Module(\"Billing\")", StringComparison.Ordinal), "Billing.Domain")
            .WithEntityFrameworkRuntime()
            .RunCoreAnd(GeneratorTestHost.EntityFrameworkGenerators());

        result.ShouldCompile();
        result.ReportedDiagnostics.Should().BeEmpty();
        result.GeneratedSources.Should().NotContain(source => source.HintName.Contains(Hint), "another module's events are that module's to register");
    }

    [Fact]
    public void Events_of_a_project_with_its_own_registration_are_not_registered_twice()
    {
        // The persistence project references Entity Framework, so it wrote Add{Module}IntegrationEvents() for its own event.
        var result = Infrastructure(source:
                """
                using DTS.DDD.BaseTypes;

                namespace Sales.Infrastructure;

                public sealed record StockCounted(int Count) : DomainEvent;
                """)
            .WithEntityFrameworkRuntime()
            .WithReferencedProject(
                "Sales.Persistence",
                project => project
                    .WithModule("SalesPersistence")
                    .WithSource(
                        ModuleAttribute +
                        """

                        namespace Sales.Persistence;

                        public sealed record OrderArchived(string OrderId) : DTS.DDD.BaseTypes.DomainEvent;
                        """),
                GeneratorTestHost.EntityFrameworkGenerators())
            .RunCoreAnd(GeneratorTestHost.EntityFrameworkGenerators());

        result.ShouldCompile();
        result.ShouldContain(Hint, "outbox.RegisterEvent<global::Sales.Infrastructure.StockCounted>(");
        result.ShouldNotContain(Hint, "OrderArchived", "its own project registers it");
    }

    [Fact]
    public void An_internal_domain_event_of_the_modules_project_is_DDD00033()
    {
        var result = Infrastructure()
            .WithReferencedAssembly(
                SalesDomain + "\n\ninternal sealed record OrderAudited(string OrderId) : DomainEvent;\n",
                "Sales.Domain")
            .WithEntityFrameworkRuntime()
            .RunCoreAnd(GeneratorTestHost.EntityFrameworkGenerators());

        result.ShouldCompile();
        result.ShouldHaveDiagnostic("DDD00033", at: "DTS.DDD.Abstractions.Attributes.Module(\"Sales\")").GetMessage()
            .Should().Contain("'Sales.Domain.OrderAudited' is left out of the generated integration event registration")
            .And.Contain("a domain event of Sales.Domain, a project of this module, that this project cannot see; make it public");
        result.ShouldContain(Hint, "outbox.RegisterEvent<global::Sales.Domain.OrderPlaced>(", "the events it can see are registered");
        result.ShouldNotContain(Hint, "OrderAudited");
    }

    [Fact]
    public void A_project_without_a_module_registers_only_its_own()
    {
        var result = Infrastructure(module: false, source:
                """
                using DTS.DDD.BaseTypes;

                namespace Sales.Host;

                public sealed record Started(int Attempt) : DomainEvent;
                """)
            .WithReferencedAssembly(SalesDomain, "Sales.Domain")
            .WithEntityFrameworkRuntime()
            .RunCoreAnd(GeneratorTestHost.EntityFrameworkGenerators());

        result.ShouldCompile();
        result.ShouldContain(Hint, "outbox.RegisterEvent<global::Sales.Host.Started>(");
        result.ShouldNotContain(Hint, "Sales.Domain", "a project without a module is no module's");
    }

    [Fact]
    public void An_outbound_class_for_events_that_share_an_interface_is_registered_once_per_listed_event()
    {
        var result = GeneratorTestHost.Create(
                """
                using System.Threading;
                using System.Threading.Tasks;
                using DTS.DDD.Abstractions.Attributes;
                using DTS.DDD.BaseTypes;
                using DTS.DDD.EntityFramework.Integration;
                using DTS.DDD.Interfaces;

                namespace Sales;

                public interface IOrderEvent : IDomainEvent
                {
                    string OrderId { get; }
                }

                public sealed record OrderPlaced(string OrderId) : DomainEvent, IOrderEvent;

                public sealed record OrderShipped(string OrderId) : DomainEvent, IOrderEvent;

                public sealed record OrderArchived(string OrderId) : DomainEvent, IOrderEvent;

                [IntegrationEvent("sales.order-changed", Version = 1)]
                public sealed record OrderChangedV1(string OrderId);

                internal sealed class PublishOrderChanged
                    : IOutboundIntegrationEvent<OrderPlaced, IOrderEvent, OrderChangedV1>,
                      IOutboundIntegrationEvent<OrderShipped, IOrderEvent, OrderChangedV1>
                {
                    public ValueTask<OrderChangedV1?> CreateAsync(IOrderEvent changed, CancellationToken cancellationToken)
                        => new(new OrderChangedV1(changed.OrderId));
                }
                """)
            .WithEntityFrameworkRuntime()
            .WithModule("Sales")
            .RunCoreAnd(GeneratorTestHost.EntityFrameworkGenerators());

        result.ShouldCompile();
        result.ShouldContain(Hint, "outbox.PublishWith<global::Sales.OrderPlaced, global::Sales.OrderChangedV1>(\"sales.order-changed\", 1, static services => new global::Sales.PublishOrderChanged());");
        result.ShouldContain(Hint, "outbox.PublishWith<global::Sales.OrderShipped, global::Sales.OrderChangedV1>(\"sales.order-changed\", 1, static services => new global::Sales.PublishOrderChanged());");
        result.ShouldNotContain(Hint, "PublishWith<global::Sales.OrderArchived", "the class does not list the event");
        result.ShouldNotContain(Hint, "PublishWith<global::Sales.IOrderEvent", "the outbox looks a mapping up by the type of the event");
    }

    [Fact]
    public void An_outbound_class_for_a_generic_event_of_a_package_is_registered_with_the_closed_event()
    {
        // A package such as DTS Tenancy declares its events generic over the application's ids, and declares no module.
        const string Package =
            """
            using DTS.DDD.BaseTypes;

            namespace Seats;

            public sealed record SeatAdded<TTenantId>(TTenantId TenantId, string SeatId) : DomainEvent;
            """;

        var result = GeneratorTestHost.Create(
                """
                using System.Threading;
                using System.Threading.Tasks;
                using DTS.DDD.Abstractions.Attributes;
                using DTS.DDD.EntityFramework.Integration;
                using Seats;

                namespace Sales;

                public readonly record struct StoreId(int Value);

                [IntegrationEvent("sales.seat-added", Version = 1)]
                public sealed record SeatAddedV1(int StoreId, string SeatId);

                internal sealed class PublishSeatAdded : IOutboundIntegrationEvent<SeatAdded<StoreId>, SeatAddedV1>
                {
                    public ValueTask<SeatAddedV1?> CreateAsync(SeatAdded<StoreId> added, CancellationToken cancellationToken)
                        => new(new SeatAddedV1(added.TenantId.Value, added.SeatId));
                }
                """)
            .WithReferencedAssembly(Package, "Seats")
            .WithEntityFrameworkRuntime()
            .WithModule("Sales")
            .RunCoreAnd(GeneratorTestHost.EntityFrameworkGenerators());

        result.ShouldCompile();
        result.ShouldContain(
            Hint,
            "outbox.PublishWith<global::Seats.SeatAdded<global::Sales.StoreId>, global::Sales.SeatAddedV1>(\"sales.seat-added\", 1, static services => new global::Sales.PublishSeatAdded());");
        result.ShouldNotContain(Hint, "RegisterEvent<global::Seats", "the package registers its own events, closed over the application's ids");
    }
}
