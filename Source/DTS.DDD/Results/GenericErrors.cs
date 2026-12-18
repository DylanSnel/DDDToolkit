namespace DTS.DDD.Results;

// The generic errors for the refusals that repeat per type. Each one builds its code from the prefix and the name of
// T, see ErrorNames: NotFound<SeatAggregate> in a module with the prefix tenancy has the code Tenancy.Seat.NotFound.

/// <summary>There is no <typeparamref name="T"/> with this id. Code: <c>{prefix}.{name}.NotFound</c>. Argument: <c>Id</c>, when the id is given.</summary>
/// <typeparam name="T">The type that was not found, such as an aggregate.</typeparam>
public sealed record NotFound<T> : NotFoundError
{
    /// <param name="id">The id that was asked for, or null.</param>
    public NotFound(object? id = null)
        : base(ErrorNames.CodeOf(typeof(T), "{0}.NotFound"), "The " + Words<T>() + " was not found.", IdArgument(id))
        => Id = id;

    /// <summary>The id that was asked for, or null.</summary>
    public object? Id { get; }

    internal static string Words<TType>() => ErrorNames.WordsOf(typeof(TType));

    internal static IEnumerable<KeyValuePair<string, object?>> IdArgument(object? id)
        => id is null ? [] : [new KeyValuePair<string, object?>("Id", id)];

    internal static IEnumerable<KeyValuePair<string, object?>> Arguments(params (string Name, object? Value)[] arguments)
        => arguments.Select(static argument => new KeyValuePair<string, object?>(argument.Name, argument.Value));
}

/// <summary>
/// The state of the <typeparamref name="T"/> does not allow the action. Code: <c>{prefix}.{name}.State</c>.
/// Arguments: <c>State</c>, such as <c>suspended</c>, and <c>Action</c>, such as <c>Grant</c>.
/// </summary>
/// <typeparam name="T">The type whose state refuses the action.</typeparam>
public sealed record StateConflict<T> : ConflictError
{
    /// <param name="state">The current state, such as <c>suspended</c>.</param>
    /// <param name="action">The action that was refused, such as <c>Grant</c>.</param>
    public StateConflict(string state, string action)
        : base(
            ErrorNames.CodeOf(typeof(T), "{0}.State"),
            "The " + NotFound<T>.Words<T>() + " is " + state + ", so it cannot " + action + ".",
            NotFound<T>.Arguments(("State", state), ("Action", action)))
    {
        State = state;
        Action = action;
    }

    /// <summary>The current state.</summary>
    public string State { get; }

    /// <summary>The action that was refused.</summary>
    public string Action { get; }
}

/// <summary>The <typeparamref name="T"/> is not active, so nothing new goes to it. Code: <c>{prefix}.{name}.NotActive</c>. Argument: <c>Id</c>, when the id is given.</summary>
/// <typeparam name="T">The type that is not active.</typeparam>
public sealed record NotActive<T> : ConflictError
{
    /// <param name="id">The id of the item, or null.</param>
    public NotActive(object? id = null)
        : base(ErrorNames.CodeOf(typeof(T), "{0}.NotActive"), "The " + NotFound<T>.Words<T>() + " is not active.", NotFound<T>.IdArgument(id))
        => Id = id;

    /// <summary>The id of the item, or null.</summary>
    public object? Id { get; }
}

/// <summary>The <typeparamref name="T"/> is archived already. Code: <c>{prefix}.{name}.Archived</c>. Argument: <c>Id</c>, when the id is given.</summary>
/// <typeparam name="T">The type that is archived.</typeparam>
public sealed record Archived<T> : ConflictError
{
    /// <param name="id">The id of the item, or null.</param>
    public Archived(object? id = null)
        : base(ErrorNames.CodeOf(typeof(T), "{0}.Archived"), "The " + NotFound<T>.Words<T>() + " is archived.", NotFound<T>.IdArgument(id))
        => Id = id;

    /// <summary>The id of the item, or null.</summary>
    public object? Id { get; }
}

/// <summary>The <typeparamref name="T"/> is not archived. Code: <c>{prefix}.{name}.NotArchived</c>. Argument: <c>Id</c>, when the id is given.</summary>
/// <typeparam name="T">The type that is not archived.</typeparam>
public sealed record NotArchived<T> : ConflictError
{
    /// <param name="id">The id of the item, or null.</param>
    public NotArchived(object? id = null)
        : base(ErrorNames.CodeOf(typeof(T), "{0}.NotArchived"), "The " + NotFound<T>.Words<T>() + " is not archived.", NotFound<T>.IdArgument(id))
        => Id = id;

    /// <summary>The id of the item, or null.</summary>
    public object? Id { get; }
}

/// <summary>A <typeparamref name="T"/> with the same key exists already. Code: <c>{prefix}.{name}.Duplicate</c>. Argument: <c>Id</c>, when the id is given.</summary>
/// <typeparam name="T">The type that exists already.</typeparam>
public sealed record Duplicate<T> : ConflictError
{
    /// <param name="id">The id or key of the item, or null.</param>
    public Duplicate(object? id = null)
        : base(ErrorNames.CodeOf(typeof(T), "{0}.Duplicate"), "The " + NotFound<T>.Words<T>() + " exists already.", NotFound<T>.IdArgument(id))
        => Id = id;

    /// <summary>The id or key of the item, or null.</summary>
    public object? Id { get; }
}
