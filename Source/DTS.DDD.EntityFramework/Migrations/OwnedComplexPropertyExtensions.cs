using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// The model snapshot that `dotnet ef` writes always imports this namespace, so the compiler resolves b1.ComplexProperty(...) to
// the method below.
#pragma warning disable IDE0130
namespace Microsoft.EntityFrameworkCore;
#pragma warning restore IDE0130

/// <summary>
/// The method that a migration's model snapshot calls for a <c>[ValueObject]</c> on a child entity.
/// <c>AddDDDToolkitConventions()</c> maps the value object as a complex property of the owned type. <c>dotnet ef migrations add</c>
/// then writes <c>b1.ComplexProperty(...)</c> in the snapshot. Entity Framework Core 10 and 11 have no such method on
/// <see cref="OwnedNavigationBuilder"/>.
/// </summary>
public static class OwnedComplexPropertyExtensions
{
    /// <summary>Adds the complex property to the owned type, or configures the one that it has. Only a generated snapshot calls this method.</summary>
    /// <param name="builder">The builder of the owned type.</param>
    /// <param name="propertyType">The type of the property, <c>Dictionary&lt;string, object&gt;</c> in a snapshot.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="complexTypeName">The name of the complex type in the model.</param>
    /// <param name="buildAction">Configures the columns of the complex property.</param>
    /// <returns>The builder of the owned type.</returns>
    public static OwnedNavigationBuilder ComplexProperty(
        this OwnedNavigationBuilder builder,
        Type propertyType,
        string propertyName,
        string complexTypeName,
        Action<ComplexPropertyBuilder> buildAction)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(propertyType);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentException.ThrowIfNullOrEmpty(complexTypeName);
        ArgumentNullException.ThrowIfNull(buildAction);

        IMutableTypeBase owned = builder.OwnedEntityType;
        var property = owned.FindComplexProperty(propertyName)
            ?? owned.AddComplexProperty(propertyName, propertyType, propertyType, complexTypeName, collection: false)
            ?? throw new InvalidOperationException($"'{owned.Name}' does not accept the complex property '{propertyName}'.");
#pragma warning disable EF1001 // The constructor is internal API of Entity Framework. No public method returns this builder for an owned type.
        buildAction(new ComplexPropertyBuilder(property));
#pragma warning restore EF1001
        return builder;
    }
}
