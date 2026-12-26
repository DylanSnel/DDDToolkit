using System.Reflection;
using DTS.DDD.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace DTS.DDD.EntityFramework.Conventions;

/// <summary>
/// Makes the unique index of every property marked <see cref="UniqueAttribute"/>, with the refusal of the marker as
/// <c>RefusesAs</c> declares it. The marker names this convention, and <c>AddDDDToolkitConventions()</c> runs it in every
/// model that maps a class with the marker.
/// <para>
/// The index covers the foreign key to the owner on a child entity, then <see cref="UniqueAttribute.Within"/>, then the
/// property. An index that the context configures over the same properties keeps its refusal, its name and its filter.
/// </para>
/// <para>
/// The model is refused while it is built when the class maps no column for one of the properties, when two markers
/// give one index two refusals, and when the class is the only one of its owner (<c>OwnsOne</c>), because its columns are
/// in the row of the owner.
/// </para>
/// </summary>
public sealed class UniqueConvention : IModelFinalizingConvention
{
    // AreNullsDistinct(false) of Npgsql, written as its annotation, because this package does not reference Npgsql.
    private const string NullsDistinct = "Npgsql:NullsDistinct";

    /// <inheritdoc />
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes().Where(static entityType => !entityType.IsPropertyBag).ToList())
        {
            foreach (var member in entityType.ClrType.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                // The base type of a hierarchy that the context maps has the index for the types below it.
                if (entityType.BaseType is { } parent && member.DeclaringType!.IsAssignableFrom(parent.ClrType))
                {
                    continue;
                }

                foreach (var unique in Attribute.GetCustomAttributes(member, typeof(UniqueAttribute), inherit: true).Cast<UniqueAttribute>())
                {
                    Map(entityType, member.Name, unique);
                }
            }
        }
    }

    private static void Map(IConventionEntityType entityType, string name, UniqueAttribute unique)
    {
        var where = "'" + entityType.DisplayName() + "." + name + "' is marked [Unique]";

        var properties = new List<IConventionProperty>();
        if (entityType.FindOwnership() is { } ownership)
        {
            if (ownership.IsUnique)
            {
                throw new InvalidOperationException(where + ", and its class is the only one of its owner, so its columns are in the row of the owner. "
                    + "Mark a property of an aggregate root or of a child entity in a collection.");
            }

            properties.AddRange(ownership.Properties);
        }

        foreach (var part in unique.Within.Append(name))
        {
            var property = entityType.FindProperty(part)
                ?? throw new InvalidOperationException(where + ", and the context maps no column for '" + part + "'. "
                    + "The index covers mapped properties of the class. Name another property, or remove the marker.");
            if (!properties.Contains(property))
            {
                properties.Add(property);
            }
        }

        // The marker is a data annotation: it wins from the conventions, such as the index of a foreign key, and what the
        // context configures wins from the marker.
        var index = entityType.Builder.HasIndex(properties, fromDataAnnotation: true)?.Metadata
            ?? throw new InvalidOperationException(where + ", and Entity Framework refuses the index over (" + string.Join(", ", properties.Select(property => property.Name)) + ").");
        if (index.Builder.IsUnique(true, fromDataAnnotation: true) is null)
        {
            throw new InvalidOperationException(where + ", and the context configures the index over the same properties with IsUnique(false).");
        }

        if (unique.NullsAreEqual)
        {
            index.Builder.HasAnnotation(NullsDistinct, false, fromDataAnnotation: true);
        }

        var refusal = IndexRefusal.From(unique.ErrorFor(entityType.ClrType));
        if (index.FindAnnotation(IndexRefusal.CodeAnnotation) is not { } declared)
        {
            refusal.WriteTo(index);
        }
        else if (declared.GetConfigurationSource() != ConfigurationSource.Explicit && IndexRefusal.Of(index) != refusal)
        {
            throw new InvalidOperationException(where + ", and another [Unique] refuses the same index as '" + declared.Value + "'.");
        }
    }
}
