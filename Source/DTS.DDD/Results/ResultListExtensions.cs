namespace DTS.DDD.Results;

/// <summary>Turns the <see cref="Result{T}"/> of a list into the result of one item.</summary>
public static class ResultListExtensions
{
    /// <summary>
    /// The first item of the list after a success, or <paramref name="error"/> when the list is empty. A failure
    /// passes on. A node resolver that reads one item through a list query returns it:
    /// <code>
    /// (await sender.Send(new ListSeatsByIdQuery(tenant, [id]), cancellationToken)).FirstOr(new SeatNotFound())
    /// </code>
    /// </summary>
    /// <param name="result">The result of the list.</param>
    /// <param name="error">The error for an empty list, such as a <see cref="NotFoundError"/>.</param>
    /// <typeparam name="T">The item.</typeparam>
    public static Result<T> FirstOr<T>(this Result<IReadOnlyList<T>> result, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return result.Bind(items => items.Count > 0 ? Result<T>.Success(items[0]) : Result<T>.Failure(error));
    }

    /// <inheritdoc cref="FirstOr{T}(Result{IReadOnlyList{T}}, Error)"/>
    public static Result<T> FirstOr<T>(this Result<IEnumerable<T>> result, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return result.Bind(items =>
        {
            using var enumerator = items.GetEnumerator();
            return enumerator.MoveNext() ? Result<T>.Success(enumerator.Current) : Result<T>.Failure(error);
        });
    }
}
