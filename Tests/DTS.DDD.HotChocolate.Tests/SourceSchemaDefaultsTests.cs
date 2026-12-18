using System.Text.Json;
using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Results;
using FluentAssertions;
using HotChocolate;
using HotChocolate.Execution;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.HotChocolate.Tests;

/// <summary>
/// <c>AddDDDToolkitSourceSchemaDefaults()</c> registers the source schema, the error filter and the toolkit's types in
/// one call.
/// </summary>
public sealed class SourceSchemaDefaultsTests
{
    [Fact]
    public async Task A_failed_result_is_a_coded_error()
    {
        var result = await (await ExecutorAsync()).ExecuteAsync("""{ stock(sku: "gone") }""", TestContext.Current.CancellationToken);
        using var answer = JsonDocument.Parse(result.ToJson());

        var error = answer.RootElement.GetProperty("errors").EnumerateArray().Should().ContainSingle().Which;
        error.GetProperty("extensions").GetProperty("code").GetString().Should().Be("stock.unknown");
    }

    [Fact]
    public async Task The_toolkit_types_hide_personal_data()
    {
        var schema = (await ExecutorAsync()).Schema.ToString();

        schema.Should().Contain("name: String!");
        schema.Should().NotContain("phone");
    }

    private static async Task<IRequestExecutor> ExecutorAsync()
        => await new ServiceCollection()
            .AddGraphQL("stock")
            .AddDDDToolkitSourceSchemaDefaults()
            .AddQueryType<Inventory>()
            .BuildRequestExecutorAsync("stock", TestContext.Current.CancellationToken);

    public sealed class Inventory
    {
        public Result<int> GetStock(string sku) => new ResultFieldsTests.Stock().GetStock(sku);

        public Warehouse GetWarehouse() => new("North", "+31 6 1234 5678");
    }

    public sealed record Warehouse(string Name, [property: PersonalData] string Phone);
}
