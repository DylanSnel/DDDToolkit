using DTS.DDD.Abstractions.Attributes;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace DTS.DDD.EntityFramework.Conventions;

/// <summary>
/// Maps a child entity, a class marked <c>[Entity&lt;TId&gt;]</c>, as an owned type of its aggregate. The generator writes
/// <c>[Owned]</c> only in a project that references Entity Framework, so this convention maps the child entities of a
/// domain project without that reference.
/// </summary>
/// <remarks>
/// The configuration of the context wins. A child entity with a <c>DbSet</c>, or one that <c>OnModelCreating</c>
/// configures with <c>Entity&lt;T&gt;()</c> or <c>HasMany</c>, keeps its own entity type. The convention runs when the
/// model is finished, because Entity Framework refuses <c>Entity&lt;T&gt;()</c> for a class that is already owned.
/// A class that derives from <c>Entity&lt;TId&gt;</c> without the attribute is left as Entity Framework maps it.
/// </remarks>
public sealed class ChildEntityConvention : IModelFinalizingConvention
{
    /// <inheritdoc />
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        // An owned type can have child entities itself. Entity Framework adds those again when it maps the owned type, so
        // the loop reads the model again after each class.
        var done = new HashSet<Type>();
        while (modelBuilder.Metadata.GetEntityTypes().FirstOrDefault(row => IsUnconfiguredChild(row) && !done.Contains(row.ClrType)) is { } child)
        {
            done.Add(child.ClrType);

            // The source DataAnnotation is the one of [Owned]. With a weaker source Entity Framework ignores the call,
            // because the discovery of navigations already added the class as an entity type.
            modelBuilder.Owned(child.ClrType, fromDataAnnotation: true);
        }
    }

    private static bool IsUnconfiguredChild(IConventionEntityType entityType)
        => !entityType.IsOwned()
            && Attribute.IsDefined(entityType.ClrType, typeof(EntityAttribute), inherit: false)
            && entityType.GetConfigurationSource() == ConfigurationSource.Convention
            && entityType.GetForeignKeys().All(key => key.GetConfigurationSource() == ConfigurationSource.Convention);
}
