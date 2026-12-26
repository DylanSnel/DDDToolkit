using DTS.DDD.Abstractions.Attributes;
using HotChocolate.Configuration;
using HotChocolate.Types;
using HotChocolate.Types.Descriptors.Configurations;
using System.Reflection;
using System.Text.RegularExpressions;

namespace DTS.DDD.HotChocolate.Interceptors;

/// <summary>
/// Names an object type or an interface type after the <see cref="DisplayNameAttribute">[DisplayName]</see> of its
/// runtime type.
/// </summary>
/// <remarks>
/// <para>
/// HotChocolate names a generic type after its type arguments, so Tenancy's
/// <c>Placement&lt;SeatId, OrganizationUnitId, RoleId&gt;</c> becomes <c>PlacementOfSeatIdAndOrganizationUnitIdAndRoleId</c>.
/// Tenancy puts <c>[DisplayName("Placement")]</c> on the class, and the type is named <c>Placement</c>.
/// </para>
/// <para>
/// A type parameter in braces is replaced by the name of its type argument. <c>[DisplayName("{TStoredFile}Upload")]</c> on
/// <c>FileUpload&lt;TStoredFile&gt;</c> names <c>FileUpload&lt;ProjectFile&gt;</c> <c>ProjectFileUpload</c>. An unknown type parameter
/// stays in the name, so the schema build fails.
/// </para>
/// <para>
/// The display name replaces HotChocolate's default name only. A name the application gives the type with
/// <c>descriptor.Name(...)</c> or <c>[GraphQLName]</c> differs from the default, and it stays. An input object type
/// keeps HotChocolate's name, because the display name of a class names its output type.
/// </para>
/// <para>
/// A display name that is not a GraphQL name fails the schema build. A GraphQL name has letters, digits and
/// underscores only, and its first character is not a digit. Registered by <see cref="DependencyInjection.AddDDDToolkitTypes"/>.
/// </para>
/// </remarks>
public sealed partial class DisplayNameTypesInterceptor : TypeInterceptor
{
    /// <summary>Replaces the default name of a type whose runtime type has a display name.</summary>
    /// <exception cref="InvalidOperationException">The display name is not a GraphQL name.</exception>
    public override void OnBeforeCompleteName(ITypeCompletionContext completionContext, TypeSystemConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(completionContext);

        var (runtimeType, kind) = configuration switch
        {
            ObjectTypeConfiguration { IsExtension: false } objectType => (objectType.RuntimeType, TypeKind.Object),
            InterfaceTypeConfiguration interfaceType => (interfaceType.RuntimeType, TypeKind.Interface),
            _ => (null, default),
        };

        if (runtimeType is null || runtimeType.GetCustomAttribute<DisplayNameAttribute>(inherit: false) is not { } display)
        {
            return;
        }

        var name = Close(display.Name, runtimeType);
        if (!GraphQLName().IsMatch(name))
        {
            throw new InvalidOperationException(
                $"The display name '{name}' of {runtimeType.FullName ?? runtimeType.Name} is not a GraphQL name. "
                + "A GraphQL name has letters, digits and underscores only, and its first character is not a digit.");
        }

        if (configuration.Name == completionContext.DescriptorContext.Naming.GetTypeName(runtimeType, kind))
        {
            configuration.Name = name;
        }
    }

    /// <summary>Replaces each type parameter in braces by the name of the type argument.</summary>
    private static string Close(string name, Type type)
    {
        if (!type.IsConstructedGenericType || !name.Contains('{', StringComparison.Ordinal))
        {
            return name;
        }

        var parameters = type.GetGenericTypeDefinition().GetGenericArguments();
        var arguments = type.GetGenericArguments();
        for (var i = 0; i < parameters.Length; i++)
        {
            var argument = arguments[i].GetCustomAttribute<DisplayNameAttribute>(inherit: false) is { } own
                ? Close(own.Name, arguments[i])
                : arguments[i].Name;
            name = name.Replace($"{{{parameters[i].Name}}}", argument, StringComparison.Ordinal);
        }

        return name;
    }

    [GeneratedRegex("^[_A-Za-z][_0-9A-Za-z]*$", RegexOptions.CultureInvariant)]
    private static partial Regex GraphQLName();
}
