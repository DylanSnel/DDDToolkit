using GreenDonut.Data;
using HotChocolate.Types.Pagination;

namespace DTS.DDD.HotChocolate.Paging;

// The compiler resolves Result<T> to DTS.DDD.Results.Result<T> before GreenDonut.Result<T>, because this directive is
// inside the namespace.
using DTS.DDD.Results;

/// <summary>Turns the <see cref="Result{T}"/> of a query that returns a page into the connection of a GraphQL field.</summary>
/// <remarks>
/// HotChocolate's generator writes the connection type only for a resolver that returns the connection itself, so a paged
/// field cannot return a <see cref="Result{T}"/>. These methods throw the error of a failed result as an
/// <c>ErrorException</c>. <c>AddDDDToolkitErrors()</c> turns the exception into the same GraphQL error, with the
/// same code, kind and arguments, as a field that returns the failed result.
/// </remarks>
public static class ResultPageExtensions
{
    /// <summary>The connection of the page, or a thrown <c>ErrorException</c> with the error of a failed result.</summary>
    public static PageConnection<T> ToConnection<T>(this Result<Page<T>> page) => new(page.Value);

    /// <summary>
    /// Waits for the request and returns the connection of its page, for example
    /// <c>=> await sender.Send(new ListOrdersQuery(paging), cancellationToken).ToConnectionAsync();</c>
    /// </summary>
    public static async Task<PageConnection<T>> ToConnectionAsync<T>(this ValueTask<Result<Page<T>>> page)
        => (await page.ConfigureAwait(false)).ToConnection();

    /// <inheritdoc cref="ToConnectionAsync{T}(ValueTask{Result{Page{T}}})"/>
    public static async Task<PageConnection<T>> ToConnectionAsync<T>(this Task<Result<Page<T>>> page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return (await page.ConfigureAwait(false)).ToConnection();
    }
}
