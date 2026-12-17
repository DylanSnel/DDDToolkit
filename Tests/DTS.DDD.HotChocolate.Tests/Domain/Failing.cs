using DTS.DDD.Access;
using DTS.DDD.Exceptions;
using DTS.DDD.Invariants;
using DTS.DDD.Results;
using DTS.DDD.Validation;

namespace DTS.DDD.HotChocolate.Tests.Domain;

/// <summary>A query root whose fields fail the ways a domain fails, for the error filter to translate.</summary>
public sealed class Failing
{
    /// <summary>A value that must not come back in any response.</summary>
    public const string RejectedStreet = "Secret Street That Is Far Too Long For Anyone";

    /// <summary>Refuses a value object for two reasons at once.</summary>
    public string Refuse()
        => throw new InvalidValueObjectException(typeof(Failing),
        [
            new ValidationError("A street is at most 40 characters.", "Street", "Street.TooLong", RejectedStreet).With("MaxLength", 40),
            new ValidationError("A city is required.", "City", "City.Required"),
        ]);

    /// <summary>Breaks an invariant that names its values.</summary>
    public string BreakInvariant()
        => throw new InvariantViolationException(typeof(Failing), "ORD_1",
        [
            new InvariantViolation("Order.OverCreditLimit", "An order may total at most 1000.", typeof(Failing), "ORD_1")
                .With("CreditLimit", 1000m),
        ]);

    /// <summary>Refuses a command, naming the value its message was built from.</summary>
    public string Refused()
        => throw new ConflictError("subscription.plan-closed", "The gold plan is closed.", new Dictionary<string, object?> { ["Plan"] = "gold", ["Seats"] = 3 }).ToException();

    /// <summary>Refuses a command for one of its inputs, which it names.</summary>
    public string RefusedAbout()
        => throw new InvalidError("subscription.plan-unknown", "There is no such plan.", arguments: new Dictionary<string, object?> { [Error.FieldArgument] = "plan" }).ToException();

    /// <summary>Refuses a command because of one of its inputs, and names that input.</summary>
    public string RefusedInput()
        => throw new InvalidError("subscription.plan-name-invalid", "A plan's name takes 1 to 40 characters.", arguments: new Dictionary<string, object?> { [Error.FieldArgument] = "name", ["Max"] = 40 }).ToException();

    /// <summary>
    /// Refuses a request none of whose ways was met, with each way's reason, as the access checks refuse one that lets one
    /// caller or another through.
    /// </summary>
    public string RefusedEveryWay()
        => throw new NotPermittedError(ToolkitRefusals.Refused, "Access to this was refused: tenancy.operators-only; tenancy.not-permitted (Key = tenancy.seats.manage).", new Dictionary<string, object?>
            {
                [ToolkitRefusals.ReasonsArgument] = new[]
                {
                    new RefusalReason("tenancy.operators-only"),
                    new RefusalReason("tenancy.not-permitted", new Dictionary<string, object?> { ["Permission"] = "tenancy.seats.manage" }),
                },
            }).ToException();

    /// <summary>Fails in a way that has nothing to do with the toolkit.</summary>
    public string Crash() => throw new InvalidOperationException("boom");
}
