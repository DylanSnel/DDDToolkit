using Convoys.Domain;
using DTS.DDD.EntityFramework.Conventions;
using DTS.DDD.EntityFramework.Storage;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using DTS.DDD.Interfaces;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DTS.DDD.EntityFramework.Tests.Conventions;

/// <summary>
/// <c>AddDDDToolkitConventions()</c> maps a generated list of ids or value objects from a domain project without Entity
/// Framework. The generator writes no <c>[BackingField]</c> in that project.
/// </summary>
public sealed class ReadOnlyCollectionConventionTests : IDisposable
{
    private readonly SqliteDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private SiloContext Create() => new(_db.Options<SiloContext>());

    [Fact]
    public void Lists_of_value_objects_and_ids_are_saved_and_loaded()
    {
        _db.EnsureCreated(Create);
        var id = SiloId.CreateUnique();
        var barge = BargeId.CreateUnique();

        using (var context = Create())
        {
            var silo = new Silo(id);
            silo.Store(CargoCode.Create("GRAIN"));
            silo.Receive(barge);
            silo.AddBay(CargoCode.Create("COAL"), CargoCode.Create("SALT"));
            context.Add(silo);
            context.SaveChanges();
        }

        using (var context = Create())
        {
            var silo = context.Set<Silo>().Single(row => row.Id == id);
            silo.Cargo.Should().Equal(CargoCode.Create("GRAIN"));
            silo.Visitors.Should().Equal(barge);
            silo.Bays.Should().ContainSingle().Which.Cargo.Should().Equal(CargoCode.Create("COAL"), CargoCode.Create("SALT"));

            silo.Store(CargoCode.Create("SAND"));
            context.SaveChanges();
        }

        using (var context = Create())
        {
            context.Set<Silo>().Single(row => row.Id == id).Cargo.Should().Equal(CargoCode.Create("GRAIN"), CargoCode.Create("SAND"));
        }
    }

    [Fact]
    public void The_element_takes_the_column_length_of_the_value_object()
    {
        using var context = Create();

        context.Model.FindEntityType(typeof(Silo))!.FindProperty(nameof(Silo.Cargo))!.GetElementType()!.GetMaxLength().Should().Be(12);
    }

    [Fact]
    public void A_list_property_written_by_hand_stays_out_of_the_model()
    {
        using var context = Create();

        context.Model.FindEntityType(typeof(Silo))!.FindProperty(nameof(Silo.Remarks)).Should().BeNull();
    }

    [Fact]
    public void A_set_with_NotMapped_stays_out_of_the_model()
    {
        using var context = Create();

        context.Model.FindEntityType(typeof(Silo))!.FindProperty(nameof(Silo.Refused)).Should().BeNull();
    }

    [Fact]
    public void A_set_of_value_objects_gives_an_error()
    {
        using var context = new YardContext(_db.Options<YardContext>());

        var model = () => context.Model;

        model.Should().Throw<InvalidOperationException>().WithMessage("'Yard.Cargo' is a generated read-only collection backed by 'HashSet*Declare the property as IReadOnlyList<CargoCode>*");
    }

    [Fact]
    public void A_list_of_a_value_object_without_a_converter_gives_an_error()
    {
        using var context = new PropertiesOnlyContext(_db.Options<PropertiesOnlyContext>());

        var model = () => context.Model;

        model.Should().Throw<InvalidOperationException>().WithMessage("'Silo.Cargo'*Add{Module}Converters()*");
    }

    /// <summary>What the generated <c>Add{Module}Converters()</c> writes for a type of another project.</summary>
    private static void Store<T, TValue>(ModelConfigurationBuilder configurationBuilder, int? maxLength = null)
        where T : ISingleValue<T, TValue>
    {
        var properties = configurationBuilder.Properties<T>().HaveConversion<SingleValueConverter<T, TValue>>();
        var mapping = configurationBuilder.DefaultTypeMapping<T>().HasConversion<SingleValueConverter<T, TValue>>();
        if (maxLength is { } length)
        {
            properties.HaveMaxLength(length);
            mapping.HasMaxLength(length);
        }
    }

    private sealed class SiloContext(DbContextOptions<SiloContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Silo>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.AddDDDToolkitConventions();
            Store<SiloId, Guid>(configurationBuilder);
            Store<BayId, Guid>(configurationBuilder);
            Store<BargeId, Guid>(configurationBuilder);
            Store<CargoCode, string>(configurationBuilder, maxLength: 12);
        }
    }

    /// <summary>Entity Framework leaves a list of <c>CargoCode</c> out of this model, because only <c>Properties</c> names the converter.</summary>
    private sealed class PropertiesOnlyContext(DbContextOptions<PropertiesOnlyContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Silo>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.AddDDDToolkitConventions();
            Store<SiloId, Guid>(configurationBuilder);
            Store<BayId, Guid>(configurationBuilder);
            Store<BargeId, Guid>(configurationBuilder);
            configurationBuilder.Properties<CargoCode>().HaveConversion<SingleValueConverter<CargoCode, string>>();
        }
    }

    private sealed class YardContext(DbContextOptions<YardContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Yard>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.AddDDDToolkitConventions();
            Store<YardId, Guid>(configurationBuilder);
            Store<CargoCode, string>(configurationBuilder);
        }
    }
}
