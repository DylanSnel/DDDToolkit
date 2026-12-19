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

    [Fact]
    public async Task A_schema_lists_the_error_records_of_the_projects_its_api_project_references()
    {
        // HarborErrors.cs is in the domain project. The schema's types and resolvers are in the API project.
        var codes = SchemaErrorCodes.For((await HarborAsync()).Schema);

        codes.Should().Equal(
            new SchemaErrorCode("Harbor.Berth.Taken", "CONFLICT", "Berth {Berth} is taken.", null),
            new SchemaErrorCode("Harbor.Vessel.Unknown", "NOT_FOUND", "No vessel has the call sign \"{CallSign}\".", "callSign"));
    }

    [Fact]
    public async Task A_schema_of_generated_type_classes_lists_the_records_of_its_project_and_no_other()
    {
        var codes = SchemaErrorCodes.For((await GalleryAsync()).Schema);

        codes.Should().Equal(new SchemaErrorCode("Gallery.Room.Closed", "NOT_FOUND", "The room is closed.", null));
    }

    [Fact]
    public async Task The_kind_is_spelled_as_the_schema_spells_its_enum_values()
    {
        var executor = await new ServiceCollection()
            .AddGraphQL()
            .AddDDDToolkitEnumValues(EnumValueSpelling.LowerSnakeCase)
            .AddHarborSchema()
            .BuildRequestExecutorAsync(cancellationToken: Cancellation);

        SchemaErrorCodes.For(executor.Schema).Select(code => code.Kind).Should().Equal("conflict", "not_found");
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

        codes.Select(code => code.Code).Should().Equal("Gallery.Room.Closed", "Harbor.Berth.Taken", "Harbor.Vessel.Unknown");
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
}
