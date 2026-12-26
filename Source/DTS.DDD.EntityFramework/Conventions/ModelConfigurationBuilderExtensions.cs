using Microsoft.EntityFrameworkCore;

namespace DTS.DDD.EntityFramework.Conventions;

/// <summary>Registers the DDDToolkit model conventions.</summary>
public static class ModelConfigurationBuilderExtensions
{
    /// <summary>
    /// Adds the DDDToolkit conventions to the model. Call it from <c>DbContext.ConfigureConventions</c>
    /// next to the generated <c>Add{Module}Converters()</c> of every assembly that declares ids or value
    /// objects:
    /// <code>
    /// protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    /// {
    ///     builder.AddDDDToolkitConventions();
    ///     builder.AddCommonConverters();   // generated, per assembly
    ///     builder.AddApiConverters();
    /// }
    /// </code>
    /// The conventions:
    /// <list type="bullet">
    ///   <item><see cref="ChildEntityConvention"/>: a child entity is an owned type of its aggregate, also when its domain project references no Entity Framework. A child entity that the context configures as an entity type stays one.</item>
    ///   <item><see cref="AggregateRootVersionConvention"/>: <c>Version</c> of every aggregate root becomes a concurrency token.</item>
    ///   <item><see cref="ReadOnlyCollectionConvention"/>: generated <c>IReadOnlyList&lt;T&gt;</c> properties of primitives and value-converted ids are mapped as primitive collections, with the element converter applied.</item>
    ///   <item><see cref="InternalMemberConvention"/>: members marked <c>[Internal]</c> are never mapped.</item>
    ///   <item><see cref="KeyPartConvention"/>: properties marked <c>[KeyPart]</c> join the primary key ahead of <c>Id</c>, and the foreign key of every owned type below it. Types without key parts are not touched.</item>
    ///   <item><see cref="MarkerConvention"/>: a class marked with an attribute that names a package's convention (<c>[ModelConvention]</c>), on the class or on a property, is mapped by that convention, as a property marked <c>[OfTenant]</c> is by Tenancy's and a class declared with <c>[Member&lt;…&gt;]</c> by Membership's. A property marked <c>[Unique]</c> gets its unique index from <see cref="UniqueConvention"/> this way. Models without such markers are not touched. It runs before the key parts, as a context's own calls do, and before the index check, so an index a package adds is checked.</item>
    ///   <item><see cref="EnumNameConvention"/>: an enum property is stored as its name, such as <c>Finished</c>, with the length of the longest name. An enum marked <c>[StoredAsNumber]</c> or <c>[Flags]</c> stays a number.</item>
    ///   <item><see cref="ChildTableNameConvention"/>: the table of an owned collection takes the name of its owner and the navigation, such as <c>TenantOnboardingSteps</c>. A table named with <c>ToTable</c> keeps that name.</item>
    ///   <item><see cref="IndexRefusalConvention"/>: an index that says what it refuses with (<c>RefusesAs</c>) is checked: it is unique, and its message names only properties the entity type maps.</item>
    /// </list>
    /// The converters stay a separate, generated call because they are produced per assembly; the
    /// conventions are the same for every context.
    /// </summary>
    public static ModelConfigurationBuilder AddDDDToolkitConventions(this ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        configurationBuilder.Conventions.Add(static _ => new InternalMemberConvention());
        configurationBuilder.Conventions.Add(static _ => new ChildEntityConvention());
        configurationBuilder.Conventions.Add(static _ => new ReadOnlyCollectionConvention());
        configurationBuilder.Conventions.Add(static _ => new MarkerConvention());
        configurationBuilder.Conventions.Add(static _ => new AggregateRootVersionConvention());
        configurationBuilder.Conventions.Add(static _ => new KeyPartConvention());
        configurationBuilder.Conventions.Add(static _ => new EnumNameConvention());
        configurationBuilder.Conventions.Add(static _ => new ChildTableNameConvention());
        configurationBuilder.Conventions.Add(static _ => new IndexRefusalConvention());

        return configurationBuilder;
    }
}
