using DTS.DDD.Abstractions.Attributes;

namespace Convoys.Domain;

[AggregateRoot<Guid>("CNV")]
public partial class Convoy
{
    private readonly List<Barge> _barges = [];
    private readonly List<Tug> _tugs = [];
    private readonly List<Buoy> _buoys = [];
    private readonly List<Raft> _rafts = [];

    public Convoy(ConvoyId id) : base(id)
    {
    }

    public Pilot? Pilot { get; set; }

    public IReadOnlyList<Barge> Barges => _barges;

    public IReadOnlyList<Tug> Tugs => _tugs;

    public IReadOnlyList<Buoy> Buoys => _buoys;

    public IReadOnlyList<Raft> Rafts => _rafts;

    public void AddBarge(string name)
    {
        var barge = new Barge(BargeId.CreateUnique(), name);
        barge.AddHatch();
        _barges.Add(barge);
    }
}

[Entity<Guid>("BRG")]
public partial class Barge
{
    private readonly List<Hatch> _hatches = [];

    public Barge(BargeId id, string name) : base(id) => Name = name;

    public string Name { get; private set; }

    public IReadOnlyList<Hatch> Hatches => _hatches;

    public void AddHatch() => _hatches.Add(new Hatch(HatchId.CreateUnique()));
}

[Entity<Guid>("HTC")]
public partial class Hatch
{
    public Hatch(HatchId id) : base(id)
    {
    }
}

[Entity<Guid>("PLT")]
public partial class Pilot
{
    public Pilot(PilotId id) : base(id)
    {
    }

    public string Name { get; set; } = string.Empty;
}

/// <summary>The context has a <c>DbSet</c> of this child entity.</summary>
[Entity<Guid>("TUG")]
public partial class Tug
{
    public Tug(TugId id) : base(id)
    {
    }
}

/// <summary>The context configures this child entity with <c>Entity&lt;T&gt;()</c>.</summary>
[Entity<Guid>("BUO")]
public partial class Buoy
{
    public Buoy(BuoyId id) : base(id)
    {
    }
}

/// <summary>The context maps this child entity with <c>HasMany</c>.</summary>
[Entity<Guid>("RFT")]
public partial class Raft
{
    public Raft(RaftId id) : base(id)
    {
    }
}
