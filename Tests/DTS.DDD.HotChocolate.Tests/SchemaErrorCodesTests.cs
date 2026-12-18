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
        "access.not-found", "access.not-own", "access.not-signed-in", "access.refused", "access.role-not-allowed", "access.system-only",
        "concurrency-conflict", "ddd.result-not-set", "ddd.value-invalid",
    ];

    [Fact]
    public async Task A_schema_lists_the_error_records_of_the_projects_its_api_project_references()
    {
        // HarborErrors.cs is in the domain project. The schema's types and resolvers are in the API project.
        var codes = SchemaErrorCodes.For((await HarborAsync()).Schema);

        codes.Where(code => code.Code.StartsWith("harbor.", StringComparison.Ordinal)).Should().Equal(
            new SchemaErrorCode("harbor.berth-not-found", "NOT_FOUND", "The berth was not found.", null),
            new SchemaErrorCode("harbor.berth-taken", "CONFLICT", "Berth {Berth} is taken.", null),
            new SchemaErrorCode("harbor.vessel-unknown", "NOT_FOUND", "No vessel has the call sign \"{CallSign}\".", "callSign"));
    }

    [Fact]
    public async Task A_schema_lists_the_refusals_of_the_core_and_the_generic_errors_that_its_projects_create()
    {
        var codes = SchemaErrorCodes.For((await HarborAsync()).Schema);

        codes.Should().ContainEquivalentOf(new SchemaErrorCode("access.not-signed-in", "NOT_PERMITTED", "Only a signed-in user can do this.", null));
        codes.Should().ContainEquivalentOf(new SchemaErrorCode("access.role-not-allowed", "NOT_PERMITTED", "The role this sign-in carries gives no access here: {Role}.", null));
        codes.Should().ContainEquivalentOf(new SchemaErrorCode("harbor.berth-not-found", "NOT_FOUND", "The berth was not found.", null));
        codes.Select(code => code.Code).Should().Contain(ToolkitCodes).And.OnlyHaveUniqueItems().And.BeInAscendingOrder(StringComparer.Ordinal);
    }

    [Fact]
    public void A_generic_error_gets_a_placeholder_for_each_text_argument()
    {
        var codes = SchemaErrorCodes.For([typeof(SchemaErrorCodesTests).Assembly]);

        codes.Should().ContainEquivalentOf(new SchemaErrorCode("tests.vessel-state", "CONFLICT", "The vessel is {State}, so it cannot {Action}.", null));
        codes.Should().ContainEquivalentOf(new SchemaErrorCode("tests.duplicate-vessel", "CONFLICT", "The vessel exists already.", null));
    }

    [Fact]
    public async Task A_schema_of_generated_type_classes_lists_the_records_of_its_project_and_no_other()
    {
        var codes = SchemaErrorCodes.For((await GalleryAsync()).Schema);

        codes.Select(code => code.Code).Should().Equal(new[] { "room.closed" }.Concat(ToolkitCodes).Order(StringComparer.Ordinal));
        codes.Should().ContainEquivalentOf(new SchemaErrorCode("room.closed", "NOT_FOUND", "The room is closed.", null));
    }

    [Fact]
    public async Task The_kind_is_spelled_as_the_schema_spells_its_enum_values()
    {
        var executor = await new ServiceCollection()
            .AddGraphQL()
            .AddDDDToolkitEnumValues(EnumValueSpelling.LowerSnakeCase)
            .AddHarborSchema()
            .BuildRequestExecutorAsync(cancellationToken: Cancellation);

        SchemaErrorCodes.For(executor.Schema).Where(code => code.Code.StartsWith("harbor.", StringComparison.Ordinal)).Select(code => code.Kind)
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
            new[] { "harbor.berth-not-found", "harbor.berth-taken", "harbor.vessel-unknown", "room.closed" }.Concat(ToolkitCodes).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_json_is_an_array_of_code_kind_message_and_field()
    {
        var json = SchemaErrorCodes.ToJson(
        [
            new SchemaErrorCode("harbor.berth-taken", "CONFLICT", "Berth {Berth} is taken.", null),
            new SchemaErrorCode("harbor.vessel-unknown", "NOT_FOUND", "No vessel has the call sign \"{CallSign}\".", "callSign"),
        ]);

        json.Should().Be(
            """
            [
              {
                "code": "harbor.berth-taken",
                "kind": "CONFLICT",
                "message": "Berth {Berth} is taken.",
                "field": null
              },
              {
                "code": "harbor.vessel-unknown",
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
    [DTS.DDD.Abstractions.Attributes.ErrorName("vessel", Prefix = "tests")]
    public sealed class Vessel
    {
        public static DTS.DDD.Results.Error InUse() => new DTS.DDD.Results.StateConflict<Vessel>("moored", "sail");

        public static DTS.DDD.Results.Error Twice() => new DTS.DDD.Results.Duplicate<Vessel>("PH-1");
    }
}
