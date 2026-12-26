using DTS.DDD.HotChocolate;
using FluentAssertions;
using Examples.Webshop.Ordering.Api.GraphQL;
using HotChocolate.Execution;
using HotChocolate.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Examples.Webshop.Tests;

/// <summary>The field of the marked type class of Ordering is in the source schema and in no other schema.</summary>
public sealed class OrderInSourceSchemaTests
{
    [Fact]
    public async Task The_item_count_of_an_order_is_in_the_source_schema_alone()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOrderingSourceSchema().AddInMemorySubscriptions();
        services.AddGraphQLServer("storefront")
            .AddGlobalObjectIdentification()
            .AddDDDToolkitTypes()
            .AddDDDToolkitErrors()
            .AddOrderingGraphQL()
            .AddInMemorySubscriptions();
        await using var provider = services.BuildServiceProvider();

        (await FieldsOfOrderAsync(provider, OrderingGraphQL.SourceSchemaName)).Should().Contain(["status", "itemCount"]);
        (await FieldsOfOrderAsync(provider, "storefront")).Should().Contain("status").And.NotContain("itemCount");
    }

    private static async Task<IReadOnlyList<string>> FieldsOfOrderAsync(IServiceProvider provider, string schema)
    {
        var executor = await provider.GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync(schema, TestContext.Current.CancellationToken);
        return [.. ((IObjectTypeDefinition)executor.Schema.Types["Order"]).Fields.Select(field => field.Name)];
    }
}
