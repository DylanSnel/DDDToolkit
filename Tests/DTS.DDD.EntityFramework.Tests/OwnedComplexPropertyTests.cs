using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.EntityFramework.Conventions;
using DTS.DDD.EntityFramework.Tests.Converters;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DTS.DDD.EntityFramework.Tests;

/// <summary>A <c>[ValueObject]</c> on a child entity is a complex property, and the model snapshot of a migration compiles with it.</summary>
public sealed class OwnedComplexPropertyTests : IDisposable
{
    private readonly SqliteDatabase _db = new();

    public OwnedComplexPropertyTests() => _db.EnsureCreated(Create);

    public void Dispose() => _db.Dispose();

    private VoyageContext Create() => new(_db.Options<VoyageContext>());

    [Fact]
    public void The_model_of_the_snapshot_equals_the_model_of_the_context()
    {
        using var context = Create();
        var snapshot = context.GetService<IModelRuntimeInitializer>().Initialize(new VoyageContextModelSnapshot().Model, designTime: true);
        var model = context.GetService<IDesignTimeModel>().Model;

        var changes = context.GetService<IMigrationsModelDiffer>().GetDifferences(snapshot.GetRelationalModel(), model.GetRelationalModel());

        changes.Should().BeEmpty();
    }

    [Fact]
    public void The_snapshot_has_the_columns_of_the_value_object()
    {
        var leg = new VoyageContextModelSnapshot().Model.GetEntityTypes().Single(row => row.IsOwned());

        leg.FindComplexProperty("Window")!.IsNullable.Should().BeFalse();
        leg.FindComplexProperty("Berth")!.ComplexType.FindComplexProperty("Quay").Should().NotBeNull();
    }

    [Fact]
    public void The_snapshot_method_configures_a_complex_property_that_exists()
    {
        var builder = new ModelBuilder();
        builder.Entity("Voyage", voyage =>
        {
            voyage.Property<Guid>("Id");
            voyage.OwnsMany("VoyageLeg", "Legs", leg =>
            {
                leg.ComplexProperty(typeof(Dictionary<string, object>), "Window", "Window", window => window.Property<int>("Opens"));
                leg.ComplexProperty(typeof(Dictionary<string, object>), "Window", "Window", window => window.Property<int>("Closes"));

                leg.OwnedEntityType.FindComplexProperty("Window")!.ComplexType.GetProperties().Select(row => row.Name)
                    .Should().BeEquivalentTo("Opens", "Closes");
            });
        });
    }

    [Fact]
    public void Two_children_and_the_root_can_hold_the_same_value()
    {
        var id = VoyageId.CreateUnique();
        using (var context = Create())
        {
            var voyage = new Voyage(id, new TideWindow(1, 2));
            voyage.AddLeg(voyage.Window);
            voyage.AddLeg(voyage.Window);
            context.Add(voyage);
            context.SaveChanges();
        }

        using (var context = Create())
        {
            context.Set<Voyage>().Single(row => row.Id == id).Legs.Should().HaveCount(2)
                .And.OnlyContain(leg => leg.Window == new TideWindow(1, 2) && leg.Berth.Quay.Name == "North");
        }
    }
}

[AggregateRoot<Guid>("VYG")]
public partial class Voyage
{
    public Voyage(VoyageId id, TideWindow window) : base(id) => Window = window;

    private Voyage(VoyageId id) : base(id) => Window = null!;

    public TideWindow Window { get; private set; }

    public partial IReadOnlyList<VoyageLeg> Legs { get; }

    public void AddLeg(TideWindow window) => _legs.Add(new VoyageLeg(VoyageLegId.CreateUnique(), window));
}

[Entity<Guid>("VYL")]
public partial class VoyageLeg
{
    public VoyageLeg(VoyageLegId id, TideWindow window) : base(id)
    {
        Window = window;
        Berth = new BerthPlace(new QuayName("North"), 1);
    }

    private VoyageLeg(VoyageLegId id) : base(id)
    {
        Window = null!;
        Berth = null!;
    }

    public TideWindow Window { get; private set; }

    public BerthPlace Berth { get; private set; }
}

[ValueObject]
public partial record TideWindow(int Opens, int Closes);

[ValueObject]
public partial record BerthPlace(QuayName Quay, int Number);

[ValueObject]
public partial record QuayName(string Name);

public sealed class VoyageContext(DbContextOptions<VoyageContext> options) : DbContext(options)
{
    public DbSet<Voyage> Voyages => Set<Voyage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.AddDDDToolkitConventions();
        configurationBuilder.AddEfTestsConverters();
    }
}

/// <summary>The snapshot in the form that <c>dotnet ef migrations add</c> writes.</summary>
[DbContext(typeof(VoyageContext))]
public sealed class VoyageContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity("DTS.DDD.EntityFramework.Tests.Voyage", b =>
            {
                b.Property<Guid>("Id")
                    .HasColumnType("TEXT");

                b.Property<long>("Version")
                    .IsConcurrencyToken()
                    .HasColumnType("INTEGER");

                b.ComplexProperty(typeof(Dictionary<string, object>), "Window", "DTS.DDD.EntityFramework.Tests.Voyage.Window#TideWindow", b1 =>
                    {
                        b1.IsRequired();

                        b1.Property<int>("Closes")
                            .HasColumnType("INTEGER");

                        b1.Property<int>("Opens")
                            .HasColumnType("INTEGER");
                    });

                b.HasKey("Id");

                b.ToTable("Voyages");
            });

        modelBuilder.Entity("DTS.DDD.EntityFramework.Tests.Voyage", b =>
            {
                b.OwnsMany("DTS.DDD.EntityFramework.Tests.VoyageLeg", "Legs", b1 =>
                    {
                        b1.Property<Guid>("VoyageId")
                            .HasColumnType("TEXT");

                        b1.Property<Guid>("Id")
                            .HasColumnType("TEXT");

                        b1.ComplexProperty(typeof(Dictionary<string, object>), "Berth", "DTS.DDD.EntityFramework.Tests.VoyageLeg.Berth#BerthPlace", b2 =>
                            {
                                b2.IsRequired();

                                b2.Property<int>("Number")
                                    .HasColumnType("INTEGER");

                                b2.ComplexProperty(typeof(Dictionary<string, object>), "Quay", "DTS.DDD.EntityFramework.Tests.VoyageLeg.Berth#BerthPlace.Quay#QuayName", b3 =>
                                    {
                                        b3.IsRequired();

                                        b3.Property<string>("Name")
                                            .IsRequired()
                                            .HasColumnType("TEXT");
                                    });
                            });

                        b1.ComplexProperty(typeof(Dictionary<string, object>), "Window", "DTS.DDD.EntityFramework.Tests.VoyageLeg.Window#TideWindow", b2 =>
                            {
                                b2.IsRequired();

                                b2.Property<int>("Closes")
                                    .HasColumnType("INTEGER");

                                b2.Property<int>("Opens")
                                    .HasColumnType("INTEGER");
                            });

                        b1.HasKey("VoyageId", "Id");

                        b1.ToTable("VoyageLegs");

                        b1.WithOwner()
                            .HasForeignKey("VoyageId");
                    });

                b.Navigation("Legs");
            });
    }
}
