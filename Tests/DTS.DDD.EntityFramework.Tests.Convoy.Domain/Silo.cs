using System.ComponentModel.DataAnnotations.Schema;
using DTS.DDD.Abstractions.Attributes;

namespace Convoys.Domain;

/// <summary>An aggregate with lists of ids and of value objects. This project has no <c>[BackingField]</c> attribute, so the generated lists carry none.</summary>
[AggregateRoot<Guid>("SIL")]
public partial class Silo
{
    private readonly List<string> _remarks = [];

    public Silo(SiloId id) : base(id)
    {
    }

    public partial IReadOnlyList<CargoCode> Cargo { get; }

    public partial IReadOnlyList<BargeId> Visitors { get; }

    public partial IReadOnlyList<Bay> Bays { get; }

    /// <summary>Entity Framework cannot map a set of value objects. <c>[NotMapped]</c> leaves the property out of the model.</summary>
    [NotMapped]
    public partial IReadOnlySet<CargoCode> Refused { get; }

    /// <summary>Written by hand, so the convention leaves the property out of the model.</summary>
    public IReadOnlyList<string> Remarks => _remarks;

    public void Store(CargoCode code) => _cargo.Add(code);

    public void Receive(BargeId barge) => _visitors.Add(barge);

    public void AddBay(params CargoCode[] cargo) => _bays.Add(new Bay(BayId.CreateUnique(), cargo));
}

[Entity<Guid>("BAY")]
public partial class Bay
{
    private Bay(BayId id) : base(id)
    {
    }

    public Bay(BayId id, IEnumerable<CargoCode> cargo) : base(id) => _cargo.AddRange(cargo);

    public partial IReadOnlyList<CargoCode> Cargo { get; }
}

[SingleValueObject<string>(ColumnLength: 12)]
public partial record CargoCode
{
    public static CargoCode Create(string value) => new(value);
}

/// <summary>An aggregate with a set of value objects, which Entity Framework cannot map as a primitive collection.</summary>
[AggregateRoot<Guid>("YRD")]
public partial class Yard
{
    public Yard(YardId id) : base(id)
    {
    }

    public partial IReadOnlySet<CargoCode> Cargo { get; }
}
