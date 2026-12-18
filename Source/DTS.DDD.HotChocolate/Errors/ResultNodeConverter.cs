using System.Diagnostics.CodeAnalysis;
using DTS.DDD.Results;
using HotChocolate;
using HotChocolate.Utilities;

namespace DTS.DDD.HotChocolate.Errors;

/// <summary>
/// Converts a <see cref="DTS.DDD.Results.Result{T}"/> to its value for HotChocolate. The <c>node</c> and <c>nodes</c> fields call a
/// <c>[NodeResolver]</c> without the field formatters of <see cref="Interceptors.ResultFieldsInterceptor"/>, and convert
/// its result to the runtime type of the node. A success becomes the value. A failure becomes an <see cref="IError"/>
/// with the <see cref="ErrorException"/> of the failure. HotChocolate reports that error and sets <c>node</c> to null,
/// and the error filter writes the code, kind, field and arguments.
/// </summary>
internal sealed class ResultNodeConverter : IChangeTypeProvider
{
    /// <inheritdoc />
    public bool TryCreateConverter(Type source, Type target, ChangeTypeProvider root, [NotNullWhen(true)] out ChangeType? converter)
    {
        if (source.IsGenericType
            && source.GetGenericTypeDefinition() == typeof(DTS.DDD.Results.Result<>)
            && target.IsAssignableFrom(source.GetGenericArguments()[0]))
        {
            converter = Convert;
            return true;
        }

        converter = null;
        return false;
    }

    private static object? Convert(object? source)
        => source switch
        {
            IResultState { ErrorOrNull: { } error } => ErrorBuilder.New()
                .SetMessage(error.Message)
                .SetException(error.ToException())
                .Build(),
            IResultState success => success.ValueOrNull,
            _ => source,
        };
}
