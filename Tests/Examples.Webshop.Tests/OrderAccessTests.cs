using DTS.DDD.Abstractions.Access;
using Examples.Webshop.Ordering.Contracts;
using Examples.Webshop.SharedKernel;
using FluentAssertions;

namespace Examples.Webshop.Tests;

/// <summary>
/// Ordering's row access rules asked in C#, without a database: the same rules the Supabase build writes
/// as policies, so what these say is what Postgres enforces.
/// </summary>
public class OrderAccessTests
{
    private static readonly Guid Alice = Guid.Parse("a11ce000-0000-4000-8000-000000000001");

    private static readonly Guid Bob = Guid.Parse("b0b00000-0000-4000-8000-000000000002");

    private static Order PlacedBy(Guid? customer)
        => new(
            OrderId.CreateSequential(),
            new Address("Oudegracht 1", "Utrecht", "3511 AA").ToValid(),
            [new OrderLine(OrderLineId.CreateSequential(), "MUG", 1, new Money(8m, Money.Euro))],
            customer is { } id ? new CustomerId(id) : null);

    [Fact]
    public void A_customer_has_their_own_orders_and_not_somebody_elses()
    {
        var alices = PlacedBy(Alice);

        ACustomerHasTheirOrders.Allows(alices, RowUser.From(CurrentUserSnapshot.User(Alice))).Should().BeTrue();
        ACustomerHasTheirOrders.Allows(alices, RowUser.From(CurrentUserSnapshot.User(Bob))).Should().BeFalse();
        ACustomerHasTheirOrders.Allows(alices, RowUser.From(CurrentUserSnapshot.Anonymous)).Should().BeFalse();
    }

    [Fact]
    public void A_guests_order_is_anybodys_who_has_its_id()
    {
        var guests = PlacedBy(null);

        ACustomerHasTheirOrders.Allows(guests, RowUser.From(CurrentUserSnapshot.Anonymous)).Should().BeTrue();
        ACustomerHasTheirOrders.Allows(guests, RowUser.From(CurrentUserSnapshot.User(Bob))).Should().BeTrue();
    }

    [Fact]
    public void An_order_is_placed_in_the_callers_own_name_or_as_a_guests_by_somebody_who_has_not_signed_in()
    {
        NobodyOrdersForSomebodyElse.Allows(PlacedBy(Alice), RowUser.From(CurrentUserSnapshot.User(Alice))).Should().BeTrue();
        NobodyOrdersForSomebodyElse.Allows(PlacedBy(null), RowUser.From(CurrentUserSnapshot.Anonymous)).Should().BeTrue();

        NobodyOrdersForSomebodyElse.Allows(PlacedBy(Bob), RowUser.From(CurrentUserSnapshot.User(Alice))).Should().BeFalse("nobody places an order for somebody else");
        NobodyOrdersForSomebodyElse.Allows(PlacedBy(Alice), RowUser.From(CurrentUserSnapshot.Anonymous)).Should().BeFalse();
    }

    [Fact]
    public void A_signed_in_customer_reads_the_earlier_prices_and_a_guest_reads_none()
    {
        var change = new CatalogPriceChange(Guid.CreateVersion7(), "MUG", new Money(8m, Money.Euro), DateTimeOffset.UnixEpoch);

        SignedInCustomersReadEarlierPrices.Allows(change, RowUser.From(CurrentUserSnapshot.User(Alice))).Should().BeTrue();
        SignedInCustomersReadEarlierPrices.Allows(change, RowUser.From(CurrentUserSnapshot.Anonymous)).Should().BeFalse();
    }

    [Fact]
    public void The_customer_of_a_caller_is_their_user_and_a_guest_has_none()
    {
        Answering(CurrentUserSnapshot.User(Alice)).CustomerIdOrNull.Should().Be(new CustomerId(Alice));
        Answering(CurrentUserSnapshot.Anonymous).CustomerIdOrNull.Should().BeNull();
        Answering(CurrentUserSnapshot.System).CustomerIdOrNull.Should().BeNull();
    }

    [Fact]
    public void The_rules_are_written_as_the_sql_the_policies_are_made_of()
    {
        ACustomerHasTheirOrders.RowAccessSql.Should().Be("(({col:PlacedBy} IS NULL) OR ({col:PlacedBy} IS NOT DISTINCT FROM {user:uid}))");
        NobodyOrdersForSomebodyElse.RowAccessSql.Should().Be("({col:PlacedBy} IS NOT DISTINCT FROM {user:uid})");
    }
}
