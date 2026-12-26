using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.EntityFramework.Conventions;
using DTS.DDD.EntityFramework.Interceptors;
using DTS.DDD.EntityFramework.Tests.Converters;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using DTS.DDD.Results;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DTS.DDD.EntityFramework.Tests.Conventions;

public sealed record BerthNumberTaken() : ConflictError(
    "Harbors.Berth.Number-Taken", "Another berth of this harbor has this number.", [new(FieldArgument, "number")]);

public sealed record MooringLineTaken() : InvalidError(
    "Harbors.Mooring.Line-Taken", "This line {is} in use.", arguments: [new(FieldArgument, "line")]);

[AggregateRoot<Guid>]
public sealed partial class Berth
{
    public Berth(int harbor, int number, string? sign = null) : base(BerthId.Create())
    {
        Harbor = harbor;
        Number = number;
        Sign = sign;
    }

    public int Harbor { get; private set; }

    [Unique<BerthNumberTaken>(nameof(Harbor))]
    public int Number { get; private set; }

    [Unique(nameof(Harbor), NullsAreEqual = true)]
    public string? Sign { get; private set; }

    public partial IReadOnlyList<Mooring> Moorings { get; }

    public void Moor(int line) => _moorings.Add(new Mooring(line));
}

[Entity<Guid>]
public sealed partial class Mooring
{
    public Mooring(int line) : base(MooringId.Create()) => Line = line;

    [Unique<MooringLineTaken>]
    public int Line { get; private set; }
}

[AggregateRoot<Guid>]
public sealed partial class Quay
{
    public Quay(Guid region) : base(QuayId.Create()) => Region = region;

    [KeyPart]
    public Guid Region { get; private set; }

    public partial IReadOnlyList<Crane> Cranes { get; }
}

[Entity<Guid>]
public sealed partial class Crane
{
    public Crane(Guid region, int rail) : base(CraneId.Create()) => (Region, Rail) = (region, rail);

    [KeyPart]
    public Guid Region { get; private set; }

    [Unique]
    public int Rail { get; private set; }
}

/// <summary>A property marked <c>[Unique]</c> gets the index and the refusal that <c>HasIndex</c> and <c>RefusesAs</c> give.</summary>
public sealed class UniqueConventionTests : IDisposable
{
    private readonly SqliteDatabase _db = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => _db.Dispose();

    [Fact]
    public void The_markers_give_the_same_database_and_refusals_as_the_calls_in_the_context()
    {
        using var marked = new MarkedContext(Postgres<MarkedContext>());
        using var byHand = new ByHandContext(Postgres<ByHandContext>());

        Lines(marked.Database.GenerateCreateScript()).Should().Equal(Lines(byHand.Database.GenerateCreateScript()));
        marked.Database.GenerateCreateScript().Should().Contain("(\"Harbor\", \"Sign\") NULLS NOT DISTINCT");
        Refusals(marked).Should().HaveCount(3).And.BeEquivalentTo(Refusals(byHand));

        static IEnumerable<string> Lines(string script) => script.Split('\n').Order(StringComparer.Ordinal);
    }

    [Fact]
    public async Task A_save_that_breaks_the_index_gives_the_error_of_the_marker_with_its_field()
    {
        await using var context = Seeded();

        context.Add(new Berth(harbor: 2, number: 7, sign: "C"));
        await context.SaveChangesAsync(Cancellation);

        context.Add(new Berth(harbor: 1, number: 7, sign: "D"));
        var error = await RefusedAsync(context);

        error.Should().BeAssignableTo<ConflictError>();
        error.Code.Should().Be(new BerthNumberTaken().Code);
        error.Message.Should().Be(new BerthNumberTaken().Message);
        error.Field.Should().Be("number", "a check in C# gives the same field");
    }

    [Fact]
    public async Task A_marker_without_an_error_refuses_with_the_duplicate_of_the_class()
    {
        await using var context = Seeded();

        context.Add(new Berth(harbor: 1, number: 8, sign: "A"));
        var error = await RefusedAsync(context);

        error.Code.Should().Be(new Duplicate<Berth>().Code);
        error.Field.Should().BeNull();
    }

    [Fact]
    public async Task A_child_entity_is_unique_in_its_owner()
    {
        await using var context = Seeded();
        var first = new Berth(harbor: 3, number: 1, sign: "E");
        var second = new Berth(harbor: 3, number: 2, sign: "F");
        first.Moor(1);
        second.Moor(1);
        context.AddRange(first, second);
        await context.SaveChangesAsync(Cancellation);

        first.Moor(1);
        var error = await RefusedAsync(context);

        error.Should().BeOfType<InvalidError>("the refusal has the kind of the error");
        error.Code.Should().Be(new MooringLineTaken().Code);
        error.Message.Should().Be(new MooringLineTaken().Message, "a brace in the message of an error is no placeholder");
        error.Field.Should().Be("line");
    }

    [Fact]
    public void A_child_entity_of_an_owner_with_a_key_part_is_unique_in_its_owner()
    {
        using var context = new OneClassContext<Quay>(Postgres<OneClassContext<Quay>>());

        context.Database.GenerateCreateScript().Should()
            .Contain("PRIMARY KEY (\"Region\", \"QuayId\", \"Id\")")
            .And.MatchRegex("CREATE UNIQUE INDEX .* ON \"QuayCranes\" \\(\"QuayId\", \"Rail\"\\)");
    }

    [Fact]
    public void An_index_of_the_context_over_the_same_properties_keeps_its_refusal_and_its_name()
    {
        using var context = new OwnRefusalContext(_db.Options<OwnRefusalContext>());

        var index = Model(context).FindEntityType(typeof(Berth))!.GetIndexes().Single(index => index.Properties[^1].Name == nameof(Berth.Number));

        index.IsUnique.Should().BeTrue();
        index.GetDatabaseName().Should().Be("UX_Number");
        index["DDDToolkit:RefusesAs:Code"].Should().Be("berths.own");
        index["DDDToolkit:RefusesAs:Field"].Should().BeNull();
    }

    [Fact]
    public void A_marker_that_no_index_can_have_refuses_the_model()
    {
        Building<NotMapped>().Should().Throw<InvalidOperationException>().WithMessage("*'NotMapped.Number' is marked [Unique]*no column for 'Harbour'*");
        Building<TwoErrors>().Should().Throw<InvalidOperationException>().WithMessage("*'TwoErrors.Number'*another [Unique] refuses the same index*");
        Building<OnlyOne>().Should().Throw<InvalidOperationException>().WithMessage("*'Part.Number'*only one of its owner*");
        FluentActions.Invoking(() => new NotUniqueContext(_db.Options<NotUniqueContext>()).Model)
            .Should().Throw<InvalidOperationException>().WithMessage("*IsUnique(false)*");

        Func<IModel> Building<T>() where T : class => () => new OneClassContext<T>(_db.Options<OneClassContext<T>>()).Model;
    }

    [Fact]
    public void An_unexpected_error_is_no_refusal_of_an_index()
        => FluentActions.Invoking(() => new ModelBuilder().Entity<TwoErrors>().HasIndex(row => row.Number).RefusesAs(new UnexpectedError("berths.odd", "Odd.")))
            .Should().Throw<ArgumentOutOfRangeException>();

    private MarkedContext Seeded()
    {
        var context = new MarkedContext(_db.Options<MarkedContext>(options => options.AddInterceptors(new DatabaseRefusalInterceptor())));
        context.Database.EnsureCreated();
        context.Add(new Berth(harbor: 1, number: 7, sign: "A"));
        context.SaveChanges();
        return context;
    }

    private static async Task<Error> RefusedAsync(DbContext context)
        => (await FluentActions.Awaiting(() => context.SaveChangesAsync(Cancellation)).Should().ThrowAsync<ErrorException>()).Which.Error;

    // The script and the model need no server.
    private static DbContextOptions<TContext> Postgres<TContext>() where TContext : DbContext
        => new DbContextOptionsBuilder<TContext>().UseNpgsql("Host=unused").Options;

    private static IModel Model(DbContext context) => context.GetService<IDesignTimeModel>().Model;

    private static IEnumerable<string> Refusals(DbContext context)
        => Model(context).GetEntityTypes().SelectMany(type => type.GetIndexes())
            .Select(index => string.Join(" | ", index.GetAnnotations()
                .Where(annotation => annotation.Name.StartsWith("DDDToolkit:RefusesAs", StringComparison.Ordinal))
                .OrderBy(annotation => annotation.Name, StringComparer.Ordinal)
                .Select(annotation => annotation.Name + "=" + annotation.Value)
                .Prepend(index.GetDatabaseName())));

    private class MarkedContext(DbContextOptions options) : DbContext(options)
    {
        public DbSet<Berth> Berths => Set<Berth>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.AddDDDToolkitConventions();
            configurationBuilder.AddEfTestsConverters();
        }
    }

    /// <summary>The same tables, with every index configured in <c>OnModelCreating</c> and no <c>MarkerConvention</c>, so no marker adds an index.</summary>
    private sealed class ByHandContext(DbContextOptions options) : DbContext(options)
    {
        public DbSet<Berth> Berths => Set<Berth>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // The conventions of AddDDDToolkitConventions that these classes need, without MarkerConvention.
            configurationBuilder.Conventions.Add(static _ => new ChildEntityConvention());
            configurationBuilder.Conventions.Add(static _ => new AggregateRootVersionConvention());
            configurationBuilder.Conventions.Add(static _ => new ChildTableNameConvention());
            configurationBuilder.AddEfTestsConverters();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
            => modelBuilder.Entity<Berth>(berth =>
            {
                berth.HasIndex(row => new { row.Harbor, row.Number }).IsUnique().RefusesAs(new BerthNumberTaken());
                berth.HasIndex(row => new { row.Harbor, row.Sign }).IsUnique().AreNullsDistinct(false).RefusesAs(new Duplicate<Berth>());
                berth.OwnsMany(row => row.Moorings, mooring => mooring.HasIndex("BerthId", nameof(Mooring.Line)).IsUnique().RefusesAs(new MooringLineTaken()));
            });
    }

    private sealed class OwnRefusalContext(DbContextOptions options) : MarkedContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
            => modelBuilder.Entity<Berth>().HasIndex(row => new { row.Harbor, row.Number }).HasDatabaseName("UX_Number").IsUnique().RefusesAs("berths.own", "Taken.");
    }

    private sealed class NotUniqueContext(DbContextOptions options) : MarkedContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
            => modelBuilder.Entity<Berth>().HasIndex(row => new { row.Harbor, row.Number }).IsUnique(false);
    }

    private sealed class OneClassContext<T>(DbContextOptions options) : DbContext(options)
        where T : class
    {
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.AddDDDToolkitConventions();
            configurationBuilder.AddEfTestsConverters();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<T>();
            if (typeof(T) == typeof(OnlyOne))
            {
                modelBuilder.Entity<OnlyOne>().OwnsOne(row => row.Part);
            }
        }
    }

    private sealed class NotMapped
    {
        public int Id { get; set; }

        [Unique("Harbour")]
        public int Number { get; set; }
    }

    private sealed class TwoErrors
    {
        public int Id { get; set; }

        [Unique]
        [Unique<BerthNumberTaken>]
        public int Number { get; set; }
    }

    private sealed class OnlyOne
    {
        public int Id { get; set; }

        public Part Part { get; set; } = new();
    }

    private sealed class Part
    {
        [Unique]
        public int Number { get; set; }
    }
}
