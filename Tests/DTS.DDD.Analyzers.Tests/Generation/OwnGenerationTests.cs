using System.Globalization;
using DTS.DDD.Access;
using Microsoft.CodeAnalysis;

namespace DTS.DDD.Analyzers.Tests.Generation;

/// <summary>
/// <c>[Own]</c> on a member that a request declares states <c>[OwnOnly]</c>, for the request and for the requests that
/// derive from it. The tests use a <see cref="Guid"/>, whose own value is the caller's verified identity.
/// </summary>
public class OwnGenerationTests
{
    private static readonly Guid Person = Guid.Parse("a11ce000-0000-4000-8000-000000000041");

    private static GeneratorRunOutcome Run(string requests, string module = RequirementAttributeGenerationTests.Billing)
        => GeneratorTestHost.Create(module, "Billing.cs").WithSource(Usings + requests, "Requests.cs").WithDependencyInjection().RunCore();

    private const string Usings = "using System; using DTS.DDD.Access; namespace Shop.Billing; ";

    private static AccessRequirement Asked(GeneratorRunOutcome result, string typeName, params object?[] arguments)
        => ((IRequireAccess)result.Emit().New("Shop.Billing." + typeName, arguments)).RequiredAccess;

    [Theory]
    [InlineData("public sealed record CloseAccount([Own] Guid User) : IBillingRequest;")]
    [InlineData("public sealed record CloseAccount([property: Own] Guid User) : IBillingRequest;")]
    [InlineData("[OwnOnly] public sealed record CloseAccount([Own] Guid User) : IBillingRequest;")]
    public void Own_requires_the_caller_s_own_with_and_without_OwnOnly(string request)
    {
        var result = Run(request);

        result.ShouldCompile();
        result.ShouldHaveExactlyDiagnostics();
        Asked(result, "CloseAccount", Person).Should().Be(AccessRequirement.Own(Person));
    }

    [Fact]
    public void Own_takes_the_place_of_the_default_of_the_module()
    {
        var result = Run(
            "public sealed record CloseAccount([Own] Guid User) : IBillingRequest;",
            RequirementAttributeGenerationTests.Billing.Replace("[AccessRequests]", "[AccessRequests, SignedIn]", StringComparison.Ordinal));

        result.ShouldCompile();
        result.ShouldHaveExactlyDiagnostics();
        Asked(result, "CloseAccount", Person).Should().Be(AccessRequirement.Own(Person));
    }

    [Theory]
    [InlineData("public sealed record CloseAccount(Guid User) : AboutAPerson(User);")]
    [InlineData("[OwnOnly] public sealed record CloseAccount(Guid User) : AboutAPerson(User);")]
    [InlineData("public sealed record CloseAccount([Own] Guid User) : AboutAPerson(User);")]
    public void A_request_that_derives_from_a_request_with_Own_requires_the_caller_s_own_once(string request)
    {
        var result = Run("public abstract record AboutAPerson([Own] Guid User) : IBillingRequest; " + request);

        result.ShouldCompile();
        result.ShouldHaveExactlyDiagnostics();
        Asked(result, "CloseAccount", Person).Should().Be(AccessRequirement.Own(Person));
    }

    [Fact]
    public void A_derived_request_with_a_requirement_of_its_own_keeps_the_Own_of_its_base()
    {
        // [AllowAnonymous] is the one other requirement of the core that needs no package. Beside the inherited [Own] it is
        // DDD00079, which shows that the requirement of the base is read.
        var result = Run(
            """
            public abstract record AboutAPerson([Own] Guid User) : IBillingRequest;
            [AllowAnonymous] public sealed record CloseAccount(Guid User) : AboutAPerson(User);
            """);

        result.ShouldHaveExactlyDiagnostics("DDD00079");
        result.ShouldNotContain("BillingAccessBehavior.", "CloseAccount");
    }

    [Fact]
    public void A_derived_request_with_a_requirement_of_a_package_requires_both()
    {
        var result = Run(
            """
            [AttributeUsage(AttributeTargets.Class)]
            [StatesRequirement(typeof(Plans), nameof(Plans.Paid))]
            public sealed class PaidAttribute : Attribute;

            public sealed record PaidPlan : AccessRequirement;

            public static class Plans { public static AccessRequirement Paid() => new PaidPlan(); }

            public abstract record AboutAPerson([Own] Guid User) : IBillingRequest;
            [Paid] public sealed record CloseAccount(Guid User) : AboutAPerson(User);
            """);

        result.ShouldCompile();
        result.ShouldHaveExactlyDiagnostics();
        result.ShouldContain("BillingAccessBehavior.", "AccessRequirement.All(global::DTS.DDD.Access.AccessRequirement.Own(");
    }

    [Fact]
    public void OrOwn_beside_an_attribute_with_IsPermission_lets_the_caller_through_for_their_own_or_with_the_permission()
    {
        var result = Run(PermissionOfAPackage(", IsPermission = true"));

        result.ShouldCompile();
        result.ShouldHaveExactlyDiagnostics();
        result.ShouldContain("BillingAccessBehavior.", "AccessRequirement.Any(global::DTS.DDD.Access.AccessRequirement.Own(");
    }

    [Fact]
    public void OrOwn_beside_an_attribute_without_IsPermission_is_DDD00085()
        => Run(PermissionOfAPackage(string.Empty)).ShouldHaveExactlyDiagnostics("DDD00085");

    /// <summary>A package with the attribute <c>[RequiresPlan]</c>, and a request with this attribute and <c>[OrOwn]</c>.</summary>
    private static string PermissionOfAPackage(string isPermission) =>
        $$"""
        [AttributeUsage(AttributeTargets.Class)]
        [StatesRequirement(typeof(Plans), nameof(Plans.Holding){{isPermission}})]
        public sealed class RequiresPlanAttribute(string plan) : Attribute { public string Plan { get; } = plan; }

        public sealed record HoldsPlan(string Plan) : AccessRequirement;

        public static class Plans { public static AccessRequirement Holding(string plan) => new HoldsPlan(plan); }

        [RequiresPlan("team")] public sealed record GetAccountQuery([OrOwn] Guid User) : IBillingRequest;
        """;

    [Theory]
    [InlineData("[AccessRequests]", "[SignedIn] ")]
    [InlineData("[AccessRequests, SignedIn]", "")]
    public void Own_inherited_from_a_class_that_is_no_request_is_DDD00085(string module, string requirement)
    {
        var result = Run(
            "public abstract record AboutAPerson([Own] Guid User); " + requirement + "public sealed record CloseAccount(Guid User) : AboutAPerson(User), IBillingRequest;",
            RequirementAttributeGenerationTests.Billing.Replace("[AccessRequests]", module, StringComparison.Ordinal));

        result.ShouldHaveExactlyDiagnostics("DDD00085");
        result.ShouldHaveDiagnostic("DDD00085", "CloseAccount").GetMessage(CultureInfo.InvariantCulture)
            .Should().Contain("inherits 'User' [Own] from 'AboutAPerson', and is not [OwnOnly]");
    }

    [Fact]
    public void Own_inherited_from_a_class_that_is_no_request_is_allowed_where_the_request_computes_its_requirement()
    {
        var result = Run(
            """
            public abstract record AboutAPerson([Own] Guid User);
            public sealed record CloseAccount(Guid User) : AboutAPerson(User), IBillingRequest
            {
                AccessRequirement IRequireAccess.RequiredAccess => AccessRequirement.Own(User);
            }
            """);

        result.ShouldCompile();
        result.ShouldHaveExactlyDiagnostics();
    }

    [Fact]
    public void Own_of_a_base_in_another_assembly_is_DDD00085_when_the_request_marks_no_member()
    {
        // The generator reads no marker on a constructor parameter of a class in metadata. DDD00085 reports the request, and
        // the request gets no line without the inherited [Own].
        const string shared =
            """
            using System; using DTS.DDD.Abstractions.Attributes; using DTS.DDD.Access;
            namespace Shop.Shared;
            [AccessRequests] public partial interface ISharedRequest : IRequireAccess;
            public abstract record AboutAPerson([Own] Guid User) : ISharedRequest;
            """;
        GeneratorRunOutcome WithBase(string request) => GeneratorTestHost.Create(RequirementAttributeGenerationTests.Billing, "Billing.cs")
            .WithReferencedAssembly(shared, "Shop.Shared").WithSource(Usings + request, "Requests.cs").WithDependencyInjection().RunCore();

        var result = WithBase("[SignedIn] public sealed record CloseAccount(Guid User) : Shop.Shared.AboutAPerson(User), IBillingRequest;");

        result.ShouldHaveDiagnostic("DDD00085", "CloseAccount").GetMessage(CultureInfo.InvariantCulture)
            .Should().Contain("derives from 'AboutAPerson', which carries [Own], and has no member that the generator reads as [Own]");
        result.ShouldNotContain("BillingAccessBehavior.", "CloseAccount");
    }

    [Fact]
    public void SignedIn_beside_Own_alone_is_the_warning_DDD00084()
    {
        var result = Run("[SignedIn] public sealed record CloseAccount([Own] Guid User) : IBillingRequest;");

        result.ShouldCompile();
        result.ShouldHaveExactlyDiagnostics("DDD00084");
        var warning = result.ShouldHaveDiagnostic("DDD00084", "SignedIn");
        warning.Severity.Should().Be(DiagnosticSeverity.Warning);
        warning.GetMessage(CultureInfo.InvariantCulture).Should().Contain("[SignedIn] beside 'User' [Own], which requires it already");
    }
}
