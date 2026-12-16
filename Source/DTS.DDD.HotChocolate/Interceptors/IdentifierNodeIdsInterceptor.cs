using DTS.DDD.Abstractions.Interfaces;
using HotChocolate.Configuration;
using HotChocolate.Internal;
using HotChocolate.Types;
using HotChocolate.Types.Descriptors;
using HotChocolate.Types.Descriptors.Configurations;
using HotChocolate.Types.Relay;

namespace DTS.DDD.HotChocolate.Interceptors;

/// <summary>
/// Publishes every field, argument and input field over a toolkit identifier as a Relay node id (<c>ID</c>). The node
/// type is the name of the identifier without the suffix <c>Id</c>: a <c>SeatId</c> becomes a node id of type
/// <c>Seat</c>.
/// </summary>
/// <remarks>
/// <para>
/// The interceptor applies HotChocolate's <c>.ID("Seat")</c> to each member, as <c>[ID&lt;Seat&gt;]</c> would. An argument
/// <c>SeatId seat</c> prints as <c>seat: ID!</c> and refuses a node id of another type. A field <c>SeatId? PlacedBy</c>
/// prints as <c>placedBy: ID</c> and writes the node id that <c>node(id:)</c> reads.
/// </para>
/// <para>
/// A member that HotChocolate already publishes as <c>ID</c>, such as the <c>id</c> of a node type or an argument with
/// <c>[ID&lt;Pet&gt;]</c>, keeps its own configuration. An identifier whose name does not end in <c>Id</c> stays a scalar.
/// An identifier named after another type, such as a <c>CatId</c> as the id of <c>Pet</c>, needs <c>[ID&lt;Pet&gt;]</c> by
/// hand. Registered by <see cref="DependencyInjection.AddDDDToolkitNodeIds"/>.
/// </para>
/// </remarks>
public sealed class IdentifierNodeIdsInterceptor : TypeInterceptor
{
    /// <summary>Runs after the type's configuration exists and before HotChocolate registers the types it depends on.</summary>
    public override void OnBeforeRegisterDependencies(ITypeDiscoveryContext discoveryContext, TypeSystemConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(discoveryContext);

        var context = discoveryContext.DescriptorContext;
        switch (configuration)
        {
            case ObjectTypeConfiguration type:
                foreach (var field in type.Fields)
                {
                    if (!field.IsIntrospectionField && NodeTypeOf(field.Type, field.ResultType, context) is { } fieldNode)
                    {
                        var descriptor = ObjectFieldDescriptor.From(context, field);
                        descriptor.ID(fieldNode);
                        descriptor.CreateConfiguration();
                    }

                    foreach (var argument in field.Arguments)
                    {
                        if (NodeTypeOf(argument.Type, argument.RuntimeType ?? argument.Parameter?.ParameterType, context) is { } argumentNode)
                        {
                            var descriptor = ArgumentDescriptor.From(context, argument);
                            descriptor.ID(argumentNode);
                            descriptor.CreateConfiguration();
                        }
                    }
                }

                break;

            case InputObjectTypeConfiguration input:
                foreach (var field in input.Fields)
                {
                    if (NodeTypeOf(field.Type, field.RuntimeType ?? field.Property?.PropertyType, context) is { } inputNode)
                    {
                        var descriptor = InputFieldDescriptor.From(context, field);
                        descriptor.ID(inputNode);
                        descriptor.CreateConfiguration();
                    }
                }

                break;
        }
    }

    /// <summary>
    /// The node type of a member declared over a toolkit identifier, such as <c>Seat</c> for <c>SeatId</c>,
    /// <c>SeatId?</c> or <c>IReadOnlyList&lt;SeatId&gt;</c>, or null when the member is no identifier.
    /// </summary>
    /// <param name="type">The type of the member as HotChocolate configured it.</param>
    /// <param name="runtimeType">
    /// The CLR type of the member. HotChocolate's source generator writes a <see cref="FactoryTypeReference"/> without
    /// the CLR type for the fields of an <c>[ObjectType&lt;T&gt;]</c> class, so the method reads the CLR type here.
    /// </param>
    /// <param name="context">The descriptor context of the schema.</param>
    private static string? NodeTypeOf(TypeReference? type, Type? runtimeType, IDescriptorContext context)
    {
        Type? named;
        switch (type)
        {
            case ExtendedTypeReference { Type: var extended }:
                named = context.TypeInspector.CreateTypeInfo(extended).NamedType;
                break;
            case FactoryTypeReference when runtimeType is not null && context.TypeInspector.TryCreateTypeInfo(runtimeType, out var info):
                named = info.NamedType;
                break;
            default:
                return null;
        }

        if (!typeof(IEntityId).IsAssignableFrom(named) || named.IsInterface)
        {
            return null;
        }

        var name = named.Name;
        return name.Length > 2 && name.EndsWith("Id", StringComparison.Ordinal) ? name[..^2] : null;
    }
}
