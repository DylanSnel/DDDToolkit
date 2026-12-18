using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Results;

namespace DTS.DDD.HotChocolate.Tests.Harbor.Domain;

// Error records of the domain project. The API project builds the schema, and SchemaErrorCodes finds these records
// through the API project's reference to this project.

/// <summary>A berth that another vessel holds.</summary>
[ErrorCode("harbor.berth-taken", "Berth {Berth} is taken.")]
public sealed partial record BerthTaken(int Berth) : ConflictError;

/// <summary>A call sign that names no vessel of the harbor.</summary>
[ErrorCode("harbor.vessel-unknown", "No vessel has the call sign \"{CallSign}\".", Field = "callSign")]
public sealed partial record VesselUnknown(string CallSign) : NotFoundError;

/// <summary>A berth of the harbor, for the generic errors of <c>DTS.DDD.Results</c>.</summary>
public sealed class Berth
{
    /// <summary>The refusal for a berth number that the harbor does not have. Its code is <c>harbor.berth-not-found</c>.</summary>
    public static NotFound<Berth> NotFound(int number) => new NotFound<Berth>(number);
}
