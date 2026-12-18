using System.Reflection;
using System.Reflection.Emit;
using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Results;
using FluentAssertions;

namespace DTS.DDD.Tests.Results;

/// <summary>
/// The generic errors build their code from the prefix and the name of their type argument. The prefix comes from
/// <c>[ErrorName(Prefix = ...)]</c> on the type, then from the module of its assembly.
/// </summary>
public class GenericErrorTests
{
    [ErrorName("seat", Prefix = "tenancy")]
    private sealed class Seat;

    [ErrorName("grant", Prefix = "tenancy")]
    private sealed class RoleGrant;

    private sealed class InvitationAggregate;

    [ErrorName("seat", Prefix = "tenancy")]
    private abstract class SeatAggregate<TId>;

    private sealed class AppSeat : SeatAggregate<Guid>;

    [Fact]
    public void NotFound_has_the_prefix_and_the_name_of_its_type()
    {
        var error = new NotFound<Seat>(42);

        error.Code.Should().Be("tenancy.seat-not-found");
        error.Message.Should().Be("The seat was not found.");
        error.Arguments["Id"].Should().Be(42);
        new NotFound<Seat>().Arguments.Should().BeEmpty();
        error.Kind().Should().Be(ErrorKind.NotFound);
    }

    [Fact]
    public void Every_shape_puts_the_name_in_its_place()
    {
        new StateConflict<Seat>("suspended", "grant").Code.Should().Be("tenancy.seat-state");
        new NotActive<Seat>().Code.Should().Be("tenancy.seat-not-active");
        new Archived<Seat>().Code.Should().Be("tenancy.seat-archived");
        new NotArchived<Seat>().Code.Should().Be("tenancy.seat-not-archived");
        new Duplicate<RoleGrant>().Code.Should().Be("tenancy.duplicate-grant");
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
    public void Without_ErrorName_the_name_is_the_type_name_in_kebab_case_without_Aggregate()
    {
        ErrorNames.NameOf(typeof(InvitationAggregate)).Should().Be("invitation");
        ErrorNames.NameOf(typeof(StringComparer)).Should().Be("string-comparer");
    }

    [Fact]
    public void A_type_outside_a_module_without_a_prefix_gets_a_code_without_a_prefix()
        => new NotFound<InvitationAggregate>().Code.Should().Be("invitation-not-found");

    [Theory]
    [InlineData("Billing", null, "billing")]
    [InlineData("SiteDiary", null, "site-diary")]
    [InlineData("Billing", "invoicing", "invoicing")]
    public void The_prefix_comes_from_the_module_of_the_assembly(string module, string? errorPrefix, string expected)
    {
        var type = TypeInModule(module, errorPrefix);

        ErrorNames.PrefixOf(type).Should().Be(expected);
        ErrorNames.CodeOf(type, "{0}-not-found").Should().Be(expected + ".account-not-found");
    }

    [Theory]
    [InlineData("Billing", null, "harbor")]
    [InlineData("Billing", "invoicing", "invoicing")]
    [InlineData(null, null, "harbor")]
    public void The_prefix_of_DDD_ErrorPrefix_comes_after_ErrorPrefix_of_the_module(string? module, string? errorPrefix, string expected)
    {
        var type = TypeInModule(module, errorPrefix, buildPrefix: "harbor");

        ErrorNames.PrefixOf(type).Should().Be(expected);
        ErrorNames.CodeOf(type, "{0}-not-found").Should().Be(expected + ".account-not-found");
    }

    [Fact]
    public void A_derived_class_keeps_the_name_and_prefix_of_its_base_class()
        => new NotFound<AppSeat>().Code.Should().Be("tenancy.seat-not-found");

    [Fact]
    public void Two_equal_errors_are_equal()
        => new NotFound<Seat>(1).Should().Be(new NotFound<Seat>(1));

    /// <summary>
    /// A type named <c>Account</c> in a new assembly with <c>[assembly: Module(module, ErrorPrefix = errorPrefix)]</c>,
    /// and with <c>[assembly: AssemblyMetadata("DDD_ErrorPrefix", buildPrefix)]</c> as the generator writes it.
    /// </summary>
    private static Type TypeInModule(string? module, string? errorPrefix, string? buildPrefix = null)
    {
        var attributes = new List<CustomAttributeBuilder>();
        if (module is not null)
        {
            var constructor = typeof(ModuleAttribute).GetConstructor([typeof(string)])!;
            attributes.Add(errorPrefix is null
                ? new CustomAttributeBuilder(constructor, [module])
                : new CustomAttributeBuilder(constructor, [module], [typeof(ModuleAttribute).GetProperty(nameof(ModuleAttribute.ErrorPrefix))!], [errorPrefix]));
        }

        if (buildPrefix is not null)
        {
            attributes.Add(new CustomAttributeBuilder(typeof(AssemblyMetadataAttribute).GetConstructor([typeof(string), typeof(string)])!, ["DDD_ErrorPrefix", buildPrefix]));
        }

        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Module" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run, attributes);
        var type = assembly.DefineDynamicModule("Main").DefineType("Account", TypeAttributes.Public | TypeAttributes.Sealed);
        return type.CreateType();
    }
}
