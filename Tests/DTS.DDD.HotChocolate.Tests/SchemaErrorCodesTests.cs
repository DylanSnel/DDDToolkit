using DTS.DDD.HotChocolate.Errors;
using DTS.DDD.HotChocolate.Tests.Harbor.Api;
using FluentAssertions;
using Gallery.Api;
using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.HotChocolate.Tests;

/// <summary>
/// <see cref="SchemaErrorCodes"/>: the <c>[ErrorCode]</c> records of the assemblies that build a schema, and the JSON
/// of <c>error-codes.json</c> that a frontend build turns into a union type.
/// </summary>
public sealed class SchemaErrorCodesTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>The codes that the core and this package list in their error catalogs.</summary>
    private static readonly string[] ToolkitCodes =
    [
        "Access.NotFound", "Access.NotOwn", "Access.NotSignedIn", "Access.RateLimited", "Access.Refused", "Access.Role-NotAllowed",
        "Access.SystemOnly",
        "Result.NotSet",
        "Validation.EmailAddress", "Validation.Empty", "Validation.Enum", "Validation.Equal", "Validation.ExactLength",
        "Validation.ExclusiveBetween", "Validation.GreaterThan", "Validation.GreaterThanOrEqual", "Validation.InclusiveBetween",
        "Validation.Length", "Validation.LessThan", "Validation.LessThanOrEqual", "Validation.Matches", "Validation.MaximumLength",
        "Validation.MinimumLength", "Validation.Must", "Validation.NotEmpty", "Validation.NotEqual", "Validation.NotNull", "Validation.Null",
        "Validation.Value-Invalid", "concurrency-conflict",
    ];

    [Fact]
    public async Task A_schema_lists_the_error_records_of_the_projects_its_api_project_references()
    {
        // HarborErrors.cs is in the domain project. The schema's types and resolvers are in the API project.
        var codes = SchemaErrorCodes.For((await HarborAsync()).Schema);

        codes.Where(code => code.Code.StartsWith("Harbor.", StringComparison.Ordinal)).Should().Equal(
            new SchemaErrorCode("Harbor.Berth.NotFound", "NOT_FOUND", "The berth was not found.", null),
            new SchemaErrorCode("Harbor.Berth.Taken", "CONFLICT", "Berth {Berth} is taken.", null),
            new SchemaErrorCode("Harbor.Vessel.Unknown", "NOT_FOUND", "No vessel has the call sign \"{CallSign}\".", "callSign"));
    }

    [Fact]
    public async Task A_schema_lists_the_refusals_of_the_core_and_the_generic_errors_that_its_projects_create()
    {
        var codes = SchemaErrorCodes.For((await HarborAsync()).Schema);

        codes.Should().ContainEquivalentOf(new SchemaErrorCode("Access.NotSignedIn", "NOT_PERMITTED", "Only a signed-in user can do this.", null));
        codes.Should().ContainEquivalentOf(new SchemaErrorCode("Access.Role-NotAllowed", "NOT_PERMITTED", "The role this sign-in carries gives no access here: {Role}.", null));
        codes.Should().ContainEquivalentOf(new SchemaErrorCode("Harbor.Berth.NotFound", "NOT_FOUND", "The berth was not found.", null));
        codes.Should().ContainEquivalentOf(new SchemaErrorCode(
            "Validation.MaximumLength", "INVALID", "'{PropertyName}' must be at most {MaxLength} characters long. You entered {TotalLength} characters.", null));
        codes.Select(code => code.Code).Should().Contain(ToolkitCodes).And.OnlyHaveUniqueItems().And.BeInAscendingOrder(StringComparer.Ordinal);
    }

    [Fact]
    public void A_generic_error_gets_a_placeholder_for_each_text_argument()
    {
        var codes = SchemaErrorCodes.For([typeof(SchemaErrorCodesTests).Assembly]);

        codes.Should().ContainEquivalentOf(new SchemaErrorCode("Tests.Vessel.State", "CONFLICT", "The vessel is {State}, so it cannot {Action}.", null));
        codes.Should().ContainEquivalentOf(new SchemaErrorCode("Tests.Vessel.Duplicate", "CONFLICT", "The vessel exists already.", null));
    }

    [Fact]
    public void An_error_of_a_generic_class_is_listed_for_the_class_that_derives_from_it()
    {
        var codes = SchemaErrorCodes.For([typeof(SchemaErrorCodesTests).Assembly]);

        codes.Should().ContainEquivalentOf(new SchemaErrorCode("Tests.Tug.NotFound", "NOT_FOUND", "The tug was not found.", null));
        codes.Should().ContainEquivalentOf(new SchemaErrorCode("Tests.Tow.Duplicate", "CONFLICT", "The tow exists already.", null));
        codes.Select(code => code.Code).Should().NotContain(code => code.Contains("Unused", StringComparison.Ordinal));
    }

    [Fact]
    public void The_code_that_a_value_object_adds_is_listed_as_invalid()
        => SchemaErrorCodes.For([typeof(SchemaErrorCodesTests).Assembly])
            .Should().ContainEquivalentOf(new SchemaErrorCode("Tests.TugName.Invalid", "INVALID", "A tug has a name.", null));

    [Fact]
    public void A_code_of_a_value_object_and_of_a_record_is_listed_once_as_the_record()
        => SchemaErrorCodes.For([typeof(SchemaErrorCodesTests).Assembly])
            .Where(code => code.Code == "Harbor.Berth.Taken")
            .Should().ContainSingle().Which.Kind.Should().Be("CONFLICT");

    [Fact]
    public async Task A_schema_of_generated_type_classes_lists_the_records_of_its_project_and_no_other()
    {
        var codes = SchemaErrorCodes.For((await GalleryAsync()).Schema);

        codes.Select(code => code.Code).Should().Equal(new[] { "Gallery.Room.Closed" }.Concat(ToolkitCodes).Order(StringComparer.Ordinal));
        codes.Should().ContainEquivalentOf(new SchemaErrorCode("Gallery.Room.Closed", "NOT_FOUND", "The room is closed.", null));
    }

    [Fact]
    public async Task The_kind_is_spelled_as_the_schema_spells_its_enum_values()
    {
        var executor = await new ServiceCollection()
            .AddGraphQL()
            .AddDDDToolkitEnumValues(EnumValueSpelling.LowerSnakeCase)
            .AddHarborSchema()
            .BuildRequestExecutorAsync(cancellationToken: Cancellation);

        SchemaErrorCodes.For(executor.Schema).Where(code => code.Code.StartsWith("Harbor.", StringComparison.Ordinal)).Select(code => code.Kind)
            .Should().Equal("not_found", "conflict", "not_found");
    }

    [Fact]
    public async Task Several_schemas_give_one_list_ordered_by_code_with_each_code_once()
    {
        var services = new ServiceCollection();
        services.AddGraphQL("harbor").AddHarborSchema();
        services.AddGalleryServices().AddGraphQL("gallery").AddDDDToolkitErrors().AddGalleryTypes().AddDDDToolkitPermissionAuthorization();
        services.AddGraphQL("harbor-again").AddHarborSchema();
        await using var provider = services.BuildServiceProvider();

        var codes = await SchemaErrorCodes.ForAsync(provider.GetRequiredService<IRequestExecutorProvider>(), ["harbor", "gallery", "harbor-again"], Cancellation);

        codes.Select(code => code.Code).Should().Equal(
            new[] { "Gallery.Room.Closed", "Harbor.Berth.NotFound", "Harbor.Berth.Taken", "Harbor.Vessel.Unknown", "NotACallSign" }.Concat(ToolkitCodes).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_json_is_an_array_of_code_kind_message_and_field()
    {
        var json = SchemaErrorCodes.ToJson(
        [
            new SchemaErrorCode("Harbor.Berth.Taken", "CONFLICT", "Berth {Berth} is taken.", null),
            new SchemaErrorCode("Harbor.Vessel.Unknown", "NOT_FOUND", "No vessel has the call sign \"{CallSign}\".", "callSign"),
        ]);

        json.Should().Be(
            """
            [
              {
                "code": "Harbor.Berth.Taken",
                "kind": "CONFLICT",
                "message": "Berth {Berth} is taken.",
                "field": null
              },
              {
                "code": "Harbor.Vessel.Unknown",
                "kind": "NOT_FOUND",
                "message": "No vessel has the call sign \"{CallSign}\".",
                "field": "callSign"
              }
            ]

            """.ReplaceLineEndings("\n"));
    }

    private static async Task<IRequestExecutor> HarborAsync()
        => await new ServiceCollection()
            .AddGraphQL()
            .AddHarborSchema()
            .BuildRequestExecutorAsync(cancellationToken: Cancellation);

    private static async Task<IRequestExecutor> GalleryAsync()
        => await new ServiceCollection()
            .AddGalleryServices()
            .AddGraphQL()
            .AddDDDToolkitErrors()
            .AddGalleryTypes()
            .AddDDDToolkitPermissionAuthorization()
            .BuildRequestExecutorAsync(cancellationToken: Cancellation);

    /// <summary>A vessel for the generic errors that <see cref="A_generic_error_gets_a_placeholder_for_each_text_argument"/> reads.</summary>
    [DTS.DDD.Abstractions.Attributes.ErrorName("Vessel", Prefix = "Tests")]
    public sealed class Vessel
    {
        public static DTS.DDD.Results.Error InUse() => new DTS.DDD.Results.StateConflict<Vessel>("moored", "sail");

        public static DTS.DDD.Results.Error Twice() => new DTS.DDD.Results.Duplicate<Vessel>("PH-1");
    }
}

/// <summary>A tug, the class that an application declares for <see cref="TugService{TTug, TTugId}"/>.</summary>
[DTS.DDD.Abstractions.Attributes.ErrorName("Tug", Prefix = "Tests")]
public sealed class Tug;

/// <summary>The name of a tug, with one code.</summary>
[DTS.DDD.Abstractions.Attributes.SingleValueObject<string>]
public partial record TugName
{
    protected override void Validate(DTS.DDD.Validation.ValidationErrorBuilder errors)
    {
        if (string.IsNullOrWhiteSpace(Value))
        {
            errors.Add("A tug has a name.", nameof(Value), "Tests.TugName.Invalid", Value);
        }
    }
}

/// <summary>The length of a tow line, with a code that a record of the harbor project has too.</summary>
[DTS.DDD.Abstractions.Attributes.SingleValueObject<int>]
public partial record TowLineLength
{
    protected override void Validate(DTS.DDD.Validation.ValidationErrorBuilder errors)
    {
        if (Value < 10)
        {
            errors.Add("A tow line is too short.", nameof(Value), "Harbor.Berth.Taken", Value);
        }
    }
}

/// <summary>A tow, a generic class of the package that is closed over the ids of the application.</summary>
[DTS.DDD.Abstractions.Attributes.ErrorName("Tow", Prefix = "Tests")]
public sealed class Tow<TTugId>
    where TTugId : struct;

/// <summary>A generic service of a package. Its errors name type parameters.</summary>
public class TugService<TTug, TTugId>
    where TTug : class
    where TTugId : struct
{
    public static DTS.DDD.Results.Error Missing() => new DTS.DDD.Results.NotFound<TTug>();

    public static DTS.DDD.Results.Error Towed() => new DTS.DDD.Results.Duplicate<Tow<TTugId>>();
}

/// <summary>The class that the application gets, as <c>[TemplateFacade]</c> writes it. The base class <see cref="NamedTugService{TTug}"/> stays generic.</summary>
public sealed class HarborTugService : NamedTugService<Tug>;

public abstract class NamedTugService<TTug> : TugService<TTug, int>
    where TTug : class;

/// <summary>A generic service that no class derives from, so no list holds its error.</summary>
public class UnusedService<TUnused>
{
    public static DTS.DDD.Results.Error Missing() => new DTS.DDD.Results.NotFound<TUnused>();
}
