using Convoys.Domain;
using DTS.DDD.EntityFramework.Conventions;
using DTS.DDD.EntityFramework.Storage;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DTS.DDD.EntityFramework.Tests.Conventions;

/// <summary>
/// <c>AddDDDToolkitConventions()</c> maps a child entity without <c>[Owned]</c> as an owned type. The project
/// <c>DTS.DDD.EntityFramework.Tests.Convoy.Domain</c> references no Entity Framework, so its child entities have no <c>[Owned]</c>.
/// </summary>
public sealed class ChildEntityConventionTests : IDisposable
{
    private readonly SqliteDatabase _db = new();

    public ChildEntityConventionTests() => _db.EnsureCreated(Create);

    public void Dispose() => _db.Dispose();

    private ConvoyContext Create() => new(_db.Options<ConvoyContext>());

    [Fact]
    public void A_child_entity_and_its_own_children_are_owned_types()
    {
        using var context = Create();
        var model = context.Model;

        var barge = model.FindEntityTypes(typeof(Barge)).Should().ContainSingle().Which;
        barge.IsOwned().Should().BeTrue();
        barge.GetTableName().Should().Be("ConvoyBarges");
        var hatch = model.FindEntityTypes(typeof(Hatch)).Should().ContainSingle().Which;
        hatch.IsOwned().Should().BeTrue();
        hatch.GetTableName().Should().Be("BargeHatches");
    }

    [Fact]
    public void The_tables_equal_those_of_OwnsMany_and_OwnsOne_by_hand()
    {
        using var convention = Create();
        using var byHand = new ConvoyByHandContext(_db.Options<ConvoyByHandContext>());

        convention.Database.GenerateCreateScript().Should().Be(byHand.Database.GenerateCreateScript());
    }

    [Fact]
    public void A_reference_to_one_child_entity_is_owned()
    {
        using var context = Create();

        context.Model.FindEntityType(typeof(Convoy))!.FindNavigation(nameof(Convoy.Pilot))!.ForeignKey.IsOwnership.Should().BeTrue();
    }

    [Fact]
    public void An_aggregate_root_keeps_its_entity_type()
    {
        using var context = Create();

        context.Model.FindEntityType(typeof(Convoy))!.IsOwned().Should().BeFalse();
    }

    [Fact]
    public void A_child_entity_that_the_context_configures_keeps_its_entity_type()
    {
        using var context = Create();

        context.Model.FindEntityType(typeof(Tug))!.IsOwned().Should().BeFalse("the context has a DbSet of it");
        context.Model.FindEntityType(typeof(Buoy))!.IsOwned().Should().BeFalse("OnModelCreating configures it with Entity<T>()");
        context.Model.FindEntityType(typeof(Raft))!.IsOwned().Should().BeFalse("OnModelCreating maps it with HasMany");
    }

    [Fact]
    public void The_children_are_saved_and_loaded_with_the_aggregate()
    {
        var id = ConvoyId.CreateUnique();
        using (var context = Create())
        {
            var convoy = new Convoy(id) { Pilot = new Pilot(PilotId.CreateUnique()) { Name = "Ada" } };
            convoy.AddBarge("North");
            context.Add(convoy);
            context.SaveChanges();
        }

        using (var context = Create())
        {
            var convoy = context.Set<Convoy>().Single(row => row.Id == id);
            convoy.Pilot!.Name.Should().Be("Ada");
            var barge = convoy.Barges.Should().ContainSingle().Which;
            barge.Name.Should().Be("North");
            barge.Hatches.Should().ContainSingle();
        }
    }
}

public class ConvoyContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Convoy> Convoys => Set<Convoy>();

    public DbSet<Tug> Tugs => Set<Tug>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Buoy>();
        modelBuilder.Entity<Convoy>().HasMany(row => row.Rafts).WithOne();
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.AddDDDToolkitConventions();
        configurationBuilder.Properties<ConvoyId>().HaveConversion<SingleValueConverter<ConvoyId, Guid>>();
        configurationBuilder.Properties<BargeId>().HaveConversion<SingleValueConverter<BargeId, Guid>>();
        configurationBuilder.Properties<HatchId>().HaveConversion<SingleValueConverter<HatchId, Guid>>();
        configurationBuilder.Properties<PilotId>().HaveConversion<SingleValueConverter<PilotId, Guid>>();
        configurationBuilder.Properties<TugId>().HaveConversion<SingleValueConverter<TugId, Guid>>();
        configurationBuilder.Properties<BuoyId>().HaveConversion<SingleValueConverter<BuoyId, Guid>>();
        configurationBuilder.Properties<RaftId>().HaveConversion<SingleValueConverter<RaftId, Guid>>();
    }
}

public sealed class ConvoyByHandContext(DbContextOptions<ConvoyByHandContext> options) : ConvoyContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Convoy>(convoy =>
        {
            convoy.OwnsOne(row => row.Pilot);
            convoy.OwnsMany(row => row.Barges, barge => barge.OwnsMany(row => row.Hatches));
        });
        base.OnModelCreating(modelBuilder);
    }
}
