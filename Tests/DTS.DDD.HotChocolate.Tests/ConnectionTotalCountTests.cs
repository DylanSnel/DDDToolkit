using DTS.DDD.HotChocolate.Interceptors;
using FluentAssertions;
using Gallery.Api;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Types;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.HotChocolate.Tests;

/// <summary>
/// The <see cref="ConnectionTotalCountInterceptor"/> with the connection types that HotChocolate's generator writes for the
/// paged fields of <c>GalleryRoomType</c>.
/// </summary>
public sealed class ConnectionTotalCountTests
{
    [Theory]
    [InlineData("WallLabelConnection", false)]      // both fields set IncludeTotalCount = false
    [InlineData("FloorPlanConnection", true)]       // one of the two fields counts
    [InlineData("OpeningHourConnection", false)]    // the field has the default of the paging options
    [InlineData("LoanConnection", true)]            // the only field counts
    public async Task A_connection_has_totalCount_when_one_of_its_fields_counts(string connection, bool expected)
    {
        var executor = await GalleryAsync();

        executor.Schema.Types.GetType<ObjectType>(connection).Fields.ContainsField("totalCount").Should().Be(expected);
    }

    [Fact]
    public async Task A_field_without_the_option_counts_when_the_paging_options_of_the_schema_count()
    {
        var executor = await GalleryAsync(count: true);

        executor.Schema.Types.GetType<ObjectType>("OpeningHourConnection").Fields.ContainsField("totalCount").Should().BeTrue();
        executor.Schema.Types.GetType<ObjectType>("WallLabelConnection").Fields.ContainsField("totalCount").Should().BeFalse();
    }

    [Fact]
    public async Task A_connection_without_totalCount_returns_its_nodes_and_the_validation_refuses_totalCount()
    {
        var executor = await GalleryAsync();

        var page = await executor.ExecuteAsync(
            """{ room(name: "east") { labels { nodes { text } edges { cursor } pageInfo { hasNextPage } } } }""", TestContext.Current.CancellationToken);
        var refused = await executor.ExecuteAsync("""{ room(name: "east") { labels { totalCount } } }""", TestContext.Current.CancellationToken);

        page.ToJson().Should().Contain("\"text\": \"north\"").And.NotContain("errors");
        refused.ToJson().Should().Contain("The field `totalCount` does not exist on the type `WallLabelConnection`.");
    }

    private static async Task<IRequestExecutor> GalleryAsync(bool count = false)
        => await new ServiceCollection()
            .AddGalleryServices()
            .AddGraphQL()
            .ModifyPagingOptions(options => options.IncludeTotalCount = count)
            .AddDDDToolkitTypes()
            .AddDDDToolkitErrors()
            .AddGalleryTypes()
            .AddDDDToolkitPermissionAuthorization()
            .BuildRequestExecutorAsync(cancellationToken: TestContext.Current.CancellationToken);
}
