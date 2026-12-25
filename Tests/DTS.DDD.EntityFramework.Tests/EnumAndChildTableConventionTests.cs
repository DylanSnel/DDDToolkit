using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.EntityFramework.Conventions;
using DTS.DDD.EntityFramework.Tests.Converters;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DTS.DDD.EntityFramework.Tests;

/// <summary>
/// <c>AddDDDToolkitConventions()</c> stores an enum as its name and names the table of an owned collection after its
/// owner and the navigation.
/// </summary>
public sealed class EnumAndChildTableConventionTests : IDisposable
{
    private readonly SqliteDatabase _db = new();

    public EnumAndChildTableConventionTests() => _db.EnsureCreated(Create);

    public void Dispose() => _db.Dispose();

    private BerthDockContext Create() => new(_db.Options<BerthDockContext>());

    [Fact]
    public void An_enum_is_stored_as_its_name_with_the_length_of_the_longest_name()
    {
        using var context = Create();
        var status = context.Model.FindEntityType(typeof(MooringDock))!.FindProperty(nameof(MooringDock.Status))!;

        status.GetValueConverter().Should().BeOfType<EnumToStringConverter<DockStatus>>();
        status.GetMaxLength().Should().Be("UnderRepair".Length);
    }

    [Fact]
    public void An_enum_in_a_value_object_is_stored_as_its_name_with_the_length_of_the_longest_name()
    {
        using var context = Create();
        var inspection = context.Model.FindEntityType(typeof(MooringDock))!.FindComplexProperty(nameof(MooringDock.Inspection))!.ComplexType;
        var outcome = inspection.FindProperty(nameof(DockInspection.Outcome))!;

        outcome.GetValueConverter().Should().BeOfType<EnumToStringConverter<DockStatus>>();
        outcome.GetMaxLength().Should().Be("UnderRepair".Length);
        inspection.FindProperty(nameof(DockInspection.Urgency))!.GetValueConverter().Should().BeNull("the enum is marked [StoredAsNumber]");
    }

    [Fact]
    public void An_enum_in_a_value_object_of_a_value_object_is_stored_as_its_name()
    {
        using var context = Create();

        context.Model.FindEntityType(typeof(MooringDock))!.FindComplexProperty(nameof(MooringDock.Inspection))!.ComplexType
            .FindComplexProperty(nameof(DockInspection.Weather))!.ComplexType.FindProperty(nameof(DockWeather.Shift))!
            .GetValueConverter().Should().BeOfType<EnumToStringConverter<DockShift>>();
    }

    [Fact]
    public void A_nullable_enum_is_stored_as_its_name()
    {
        using var context = Create();

        context.Model.FindEntityType(typeof(MooringDock))!.FindProperty(nameof(MooringDock.LastStatus))!
            .GetValueConverter().Should().BeOfType<EnumToStringConverter<DockStatus>>();
    }

    [Fact]
    public void An_enum_marked_stored_as_number_stays_a_number()
    {
        using var context = Create();

        context.Model.FindEntityType(typeof(MooringDock))!.FindProperty(nameof(MooringDock.Priority))!
            .GetValueConverter().Should().BeNull();
    }

    [Fact]
    public void A_flags_enum_stays_a_number()
    {
        using var context = Create();

        context.Model.FindEntityType(typeof(MooringDock))!.FindProperty(nameof(MooringDock.Equipment))!
            .GetValueConverter().Should().BeNull();
    }

    [Fact]
    public void A_conversion_of_the_context_wins()
    {
        using var context = Create();

        var shift = context.Model.FindEntityType(typeof(MooringDock))!.FindProperty(nameof(MooringDock.Shift))!;

        shift.GetProviderClrType().Should().Be<byte>();
        shift.GetValueConverter().Should().BeNull();
    }

    [Fact]
    public void An_owned_collection_takes_the_name_of_its_owner_and_the_navigation()
    {
        using var context = Create();
        var model = context.Model;

        model.FindEntityType(typeof(Berth))!.GetTableName().Should().Be("MooringDockBerths");
        model.FindEntityType(typeof(Crane))!.GetTableName().Should().Be("CraneRegister", "the context named it with ToTable");
    }

    [Fact]
    public void Under_snake_case_names_an_owned_collection_takes_the_snake_case_name_of_its_owner_and_the_navigation()
    {
        using var context = new SnakeCaseDockContext(SnakeCaseOptions());
        var model = context.Model;

        model.FindEntityType(typeof(Berth))!.GetTableName().Should().Be("mooring_dock_berths");
        model.FindEntityType(typeof(Crane))!.GetTableName().Should().Be("CraneRegister", "the context named it with ToTable");
    }

    // The suite is near the limit of twenty service providers that Entity Framework caches, and a naming convention
    // needs a provider of its own. This provider is built here, so the cache keeps one provider fewer.
    private DbContextOptions<SnakeCaseDockContext> SnakeCaseOptions()
    {
        var options = _db.Options<SnakeCaseDockContext>(builder => builder.UseSnakeCaseNamingConvention());
        var services = new ServiceCollection();
        foreach (var extension in options.Extensions)
        {
            extension.ApplyServices(services);
        }

        return new DbContextOptionsBuilder<SnakeCaseDockContext>(options).UseInternalServiceProvider(services.BuildServiceProvider()).Options;
    }

    [Fact]
    public void A_dock_with_enums_and_berths_round_trips()
    {
        var id = MooringDockId.CreateUnique();
        using (var context = Create())
        {
            var dock = new MooringDock(id) { Status = DockStatus.UnderRepair, Priority = DockPriority.High, Equipment = DockEquipment.Crane | DockEquipment.Ramp, Inspection = new DockInspection(DockStatus.Closed, DockPriority.High, new DockWeather(DockShift.Night, 6)) };
            dock.AddBerth("North");
            context.Docks.Add(dock);
            context.SaveChanges();
        }

        using (var context = Create())
        {
            var dock = context.Docks.Single(row => row.Status == DockStatus.UnderRepair);
            dock.Priority.Should().Be(DockPriority.High);
            dock.Equipment.Should().Be(DockEquipment.Crane | DockEquipment.Ramp);
            dock.Berths.Should().ContainSingle().Which.Name.Should().Be("North");
            dock.Inspection.Should().Be(new DockInspection(DockStatus.Closed, DockPriority.High, new DockWeather(DockShift.Night, 6)));
            context.Docks.Count(row => row.Inspection.Outcome == DockStatus.Closed).Should().Be(1);
        }
    }
}

public enum DockStatus { Open, Closed, UnderRepair }

[StoredAsNumber]
public enum DockPriority { Low, High }

[Flags]
public enum DockEquipment { None = 0, Crane = 1, Ramp = 2 }

public enum DockShift { Day, Night }

[ValueObject]
public partial record DockWeather(DockShift Shift, int WindForce);

[ValueObject]
public partial record DockInspection(DockStatus Outcome, DockPriority Urgency, DockWeather Weather);

[EntityId<Guid>("DK")]
public readonly partial record struct MooringDockId;

[AggregateRoot<MooringDockId>]
public partial class MooringDock
{
    private readonly List<Berth> _berths = [];
    private readonly List<Crane> _cranes = [];

    public MooringDock(MooringDockId id) : base(id)
    {
    }

    public DockStatus Status { get; set; }

    public DockStatus? LastStatus { get; set; }

    public DockPriority Priority { get; set; }

    public DockEquipment Equipment { get; set; }

    public DockShift Shift { get; set; }

    public DockInspection Inspection { get; set; } = new(DockStatus.Open, DockPriority.Low, new DockWeather(DockShift.Day, 0));

    public IReadOnlyList<Berth> Berths => _berths;

    public IReadOnlyList<Crane> Cranes => _cranes;

    public void AddBerth(string name) => _berths.Add(new Berth { Name = name });
}

public sealed class Berth
{
    public int Number { get; set; }

    public string Name { get; set; } = string.Empty;
}

public sealed class Crane
{
    public int Number { get; set; }
}

public class BerthDockContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<MooringDock> Docks => Set<MooringDock>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MooringDock>(dock =>
        {
            dock.OwnsMany(row => row.Berths, berth => berth.HasKey(row => row.Number));
            dock.OwnsMany(row => row.Cranes, crane =>
            {
                crane.ToTable("CraneRegister");
                crane.HasKey(row => row.Number);
            });
            dock.Property(row => row.Shift).HasConversion<byte>();
        });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.AddDDDToolkitConventions();
        configurationBuilder.AddEfTestsConverters();
    }
}

// Entity Framework keeps one model per context type, so the snake case names need a context type of their own.
public sealed class SnakeCaseDockContext(DbContextOptions<SnakeCaseDockContext> options) : BerthDockContext(options);
