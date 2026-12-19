using System.Reflection;
using System.Reflection.Emit;
using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Results;
using FluentAssertions;

namespace DTS.DDD.Tests.Results;

/// <summary>
/// The generic errors build their code from the prefix and the name of their type argument. The prefix comes from
/// <c>[ErrorName(Prefix = ...)]</c> on the type, then from the module of its assembly. A code has PascalCase parts:
/// <c>Tenancy.Seat.NotFound</c>.
/// </summary>
public class GenericErrorTests
{
    [ErrorName("Seat", Prefix = "Tenancy")]
    private sealed class Seat;

    [ErrorName("Grant", Prefix = "Tenancy")]
    private sealed class RoleGrant;

    private sealed class InvitationAggregate;

    [ErrorName("Seat", Prefix = "Tenancy")]
    private abstract class SeatAggregate<TId>;

    private sealed class AppSeat : SeatAggregate<Guid>;

    [Fact]
    public void NotFound_has_the_prefix_and_the_name_of_its_type()
    {
        var error = new NotFound<Seat>(42);

        error.Code.Should().Be("Tenancy.Seat.NotFound");
        error.Message.Should().Be("The seat was not found.");
        error.Arguments["Id"].Should().Be(42);
        new NotFound<Seat>().Arguments.Should().BeEmpty();
        error.Kind().Should().Be(ErrorKind.NotFound);
    }

    [Fact]
    public void Every_shape_puts_the_name_in_its_place()
    {
        new StateConflict<Seat>("suspended", "grant").Code.Should().Be("Tenancy.Seat.State");
        new NotActive<Seat>().Code.Should().Be("Tenancy.Seat.NotActive");
        new Archived<Seat>().Code.Should().Be("Tenancy.Seat.Archived");
        new NotArchived<Seat>().Code.Should().Be("Tenancy.Seat.NotArchived");
        new Duplicate<RoleGrant>().Code.Should().Be("Tenancy.Grant.Duplicate");
    }

    [Fact]
    public void StateConflict_carries_the_state_and_the_action()
    {
        var error = new StateConflict<Seat>("suspended", "grant");

        error.Message.Should().Be("The seat is suspended, so it cannot grant.");
        error.Arguments["State"].Should().Be("suspended");
        error.Arguments["Action"].Should().Be("grant");
        error.Kind().Should().Be(ErrorKind.Conflict);
    }

    [Fact]
    public void Without_ErrorName_the_name_is_the_type_name_without_Aggregate()
    {
        ErrorNames.NameOf(typeof(InvitationAggregate)).Should().Be("Invitation");
        ErrorNames.NameOf(typeof(StringComparer)).Should().Be("StringComparer");
    }

    [Fact]
    public void The_message_names_the_type_in_words()
    {
        new NotFound<StringComparer>().Message.Should().Be("The string comparer was not found.");
        new Duplicate<RoleGrant>().Message.Should().Be("The grant exists already.");
    }

    [Fact]
    public void A_type_without_ErrorName_gets_the_prefix_of_its_assembly()
        => new NotFound<InvitationAggregate>().Code.Should().Be("Tests.Invitation.NotFound");

    [Fact]
    public void A_type_in_an_assembly_without_a_prefix_gets_a_code_without_a_prefix()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Plain" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("Main").DefineType("Invitation", TypeAttributes.Public | TypeAttributes.Sealed).CreateType();

        ErrorNames.CodeOf(type, "{0}.NotFound").Should().Be("Invitation.NotFound");
    }

    [Theory]
    [InlineData("Billing", null, "Billing")]
    [InlineData("SiteDiary", null, "SiteDiary")]
    [InlineData("Site Diary", null, "SiteDiary")]
    [InlineData("Billing", "Invoicing", "Invoicing")]
    public void The_prefix_comes_from_the_module_of_the_assembly(string module, string? errorPrefix, string expected)
    {
        var type = TypeInModule(module, errorPrefix);

        ErrorNames.PrefixOf(type).Should().Be(expected);
        ErrorNames.CodeOf(type, "{0}.NotFound").Should().Be(expected + ".Account.NotFound");
    }

    [Fact]
    public void The_prefix_comes_from_ErrorCodePrefix_of_an_assembly_that_is_no_module()
    {
        var constructor = typeof(ErrorCodePrefixAttribute).GetConstructor([typeof(string)])!;
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("Package" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run, [new CustomAttributeBuilder(constructor, ["Tenancy"])]);
        var type = assembly.DefineDynamicModule("Main").DefineType("TenantDomain", TypeAttributes.Public | TypeAttributes.Sealed).CreateType();

        ErrorNames.CodeOf(type, "{0}.Duplicate").Should().Be("Tenancy.TenantDomain.Duplicate");
    }

    [Fact]
    public void A_derived_class_keeps_the_name_and_prefix_of_its_base_class()
        => new NotFound<AppSeat>().Code.Should().Be("Tenancy.Seat.NotFound");

    [Fact]
    public void Two_equal_errors_are_equal()
        => new NotFound<Seat>(1).Should().Be(new NotFound<Seat>(1));

    /// <summary>A type named <c>Account</c> in a new assembly with <c>[assembly: Module(module, ErrorPrefix = errorPrefix)]</c>.</summary>
    private static Type TypeInModule(string module, string? errorPrefix)
    {
        var constructor = typeof(ModuleAttribute).GetConstructor([typeof(string)])!;
        var attribute = errorPrefix is null
            ? new CustomAttributeBuilder(constructor, [module])
            : new CustomAttributeBuilder(constructor, [module], [typeof(ModuleAttribute).GetProperty(nameof(ModuleAttribute.ErrorPrefix))!], [errorPrefix]);

        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Module" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run, [attribute]);
        var type = assembly.DefineDynamicModule("Main").DefineType("Account", TypeAttributes.Public | TypeAttributes.Sealed);
        return type.CreateType();
    }
}
