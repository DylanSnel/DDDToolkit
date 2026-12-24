using HotChocolate.Configuration;
using HotChocolate.Types;
using HotChocolate.Types.Descriptors.Configurations;
using HotChocolate.Types.Pagination;

namespace DTS.DDD.HotChocolate.Interceptors;

/// <summary>
/// Leaves <c>totalCount</c> out of the connection type of a <see cref="PageConnection{T}"/> when <c>IncludeTotalCount</c> is
/// <c>false</c> for every field that returns the connection.
/// </summary>
/// <remarks>
/// <para>
/// HotChocolate's generator writes one connection type per node type and gives each of them the field
/// <c>totalCount: Int!</c>. A page of a field with <c>IncludeTotalCount = false</c> has no count, so a client that asks
/// for <c>totalCount</c> gets an error at run time. Without the field, the validation refuses the query.
/// </para>
/// <para>
/// A field without <c>[UseConnection(IncludeTotalCount = ...)]</c> has the value of the paging options of the schema, which is
/// <c>false</c> by default. Several fields can return the connection of one node type. <c>totalCount</c> stays when
/// <c>IncludeTotalCount</c> is <c>true</c> for one of them. The connection types of <c>[UsePaging]</c> are not changed, because
/// HotChocolate adds the field to them only with <c>IncludeTotalCount = true</c>.
/// <see cref="DependencyInjection.AddDDDToolkitTypes"/> registers this interceptor.
/// </para>
/// </remarks>
public sealed class ConnectionTotalCountInterceptor : TypeInterceptor
{
    private readonly List<ObjectTypeConfiguration> types = [];
    private string totalCount = "totalCount";

    /// <summary>Keeps the configuration of each object type and each type extension.</summary>
    public override void OnAfterInitialize(ITypeDiscoveryContext discoveryContext, TypeSystemConfiguration configuration)
    {
        if (configuration is ObjectTypeConfiguration type)
        {
            types.Add(type);
            totalCount = discoveryContext.DescriptorContext.Naming.GetMemberName(nameof(PageConnection<object>.TotalCount), MemberKind.ObjectField);
        }
    }

    /// <summary>Removes <c>totalCount</c> once the fields of every type are known.</summary>
    public override void OnAfterMergeTypeExtensions()
    {
        var counts = types
            .SelectMany(type => type.Fields)
            .Where(field => IsPageConnection(field.ResultType))
            .ToLookup(field => field.ResultType!, field => field.Features.Get<PagingOptions>()?.IncludeTotalCount);

        foreach (var connection in types.Where(type => counts.Contains(type.RuntimeType) && counts[type.RuntimeType].All(count => count is false)))
        {
            if (connection.Fields.FirstOrDefault(field => field.Name == totalCount) is { } field)
            {
                connection.Fields.Remove(field);
            }
        }

        types.Clear();
    }

    private static bool IsPageConnection(Type? type)
        => type is { IsGenericType: true } && type.GetGenericTypeDefinition() == typeof(PageConnection<>);
}
