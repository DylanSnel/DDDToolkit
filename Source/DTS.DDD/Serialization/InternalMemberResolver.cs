using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Abstractions.Interfaces;

namespace DTS.DDD.Serialization;

/// <summary>
/// Leaves the members with <c>[Internal]</c> of a value object, an entity and an id out of the JSON. <c>IsValidated</c> is one of these
/// members. It changes after the first read of <c>IsValid</c>, so equal value objects would give different JSON.
/// </summary>
internal sealed class InternalMemberResolver(IJsonTypeInfoResolver? inner) : IJsonTypeInfoResolver
{
    private static readonly Type[] DomainTypes = [typeof(IValueObject), typeof(IEntity), typeof(IEntityId)];

    private readonly IJsonTypeInfoResolver _inner = inner ?? new DefaultJsonTypeInfoResolver();

    /// <inheritdoc />
    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
    {
        var info = _inner.GetTypeInfo(type, options);
        if (info is not { Kind: JsonTypeInfoKind.Object } || !Array.Exists(DomainTypes, domainType => domainType.IsAssignableFrom(type)))
        {
            return info;
        }

        for (var i = info.Properties.Count - 1; i >= 0; i--)
        {
            if (info.Properties[i].AttributeProvider?.IsDefined(typeof(InternalAttribute), inherit: true) == true)
            {
                info.Properties.RemoveAt(i);
            }
        }

        return info;
    }
}
