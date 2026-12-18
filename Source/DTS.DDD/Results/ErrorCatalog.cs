using DTS.DDD.Access;
using DTS.DDD.Validation;

namespace DTS.DDD.Results;

/// <summary>
/// A class that lists the errors that the code of its assembly makes without an <c>[ErrorCode]</c> record, such as
/// <c>Errors.Create(kind, code, message)</c> or <c>ToolkitRefusals.Refuse(code)</c>. <see cref="ErrorCatalogAttribute"/>
/// names the class, and <c>SchemaErrorCodes</c> of DTS.DDD.HotChocolate lists the errors.
/// <code>
/// [assembly: ErrorCatalog(typeof(HarborErrorCatalog))]
///
/// internal sealed class HarborErrorCatalog : IErrorCatalog
/// {
///     public static IEnumerable&lt;Error&gt; Errors =>
///     [
///         new ConflictError("harbor.tide-too-low", "The tide is too low for {Vessel}."),
///     ];
/// }
/// </code>
/// </summary>
public interface IErrorCatalog
{
    /// <summary>
    /// One error per code. The message is the English text with its placeholders, such as <c>{Vessel}</c>, as a
    /// translation of the code has them.
    /// </summary>
    static abstract IEnumerable<Error> Errors { get; }
}

/// <summary>
/// Names an <see cref="IErrorCatalog"/> of the assembly. A package of DTS puts the attribute on its assembly for the
/// codes that it returns without an <c>[ErrorCode]</c> record. The core lists the <c>access.*</c> refusals of
/// <see cref="ToolkitRefusals"/>, <c>ddd.value-invalid</c> and <c>ddd.result-not-set</c> this way.
/// </summary>
/// <param name="catalog">A class that implements <see cref="IErrorCatalog"/>.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class ErrorCatalogAttribute(Type catalog) : Attribute
{
    /// <summary>The class that implements <see cref="IErrorCatalog"/>.</summary>
    public Type Catalog { get; } = catalog;
}

/// <summary>
/// A closed generic error that the code of the assembly creates, such as <c>NotFound&lt;Vessel&gt;</c>. The generator
/// of DTS.DDD writes one attribute for each <c>new NotFound&lt;Vessel&gt;(...)</c>, <c>new StateConflict&lt;T&gt;(...)</c>,
/// <c>new NotActive&lt;T&gt;(...)</c>, <c>new Archived&lt;T&gt;(...)</c>, <c>new NotArchived&lt;T&gt;(...)</c> and
/// <c>new Duplicate&lt;T&gt;(...)</c> in the source, where <c>T</c> is a type that the assembly can name. A
/// target-typed <c>new(...)</c> gets no attribute. <c>SchemaErrorCodes</c> of DTS.DDD.HotChocolate lists the code
/// of each such error.
/// </summary>
/// <param name="error">The closed generic error type, such as <c>typeof(NotFound&lt;Vessel&gt;)</c>.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class UsesErrorAttribute(Type error) : Attribute
{
    /// <summary>The closed generic error type.</summary>
    public Type Error { get; } = error;
}

/// <summary>The errors that the core makes without an <c>[ErrorCode]</c> record.</summary>
internal sealed class ToolkitErrorCatalog : IErrorCatalog
{
    public static IEnumerable<Error> Errors =>
    [
        .. ToolkitRefusals.Codes.Select(ToolkitRefusals.Refuse),
        new InvalidError(Results.Errors.ValueInvalidCode, "The value of {" + ValidationError.ValueObjectArgument + "} is not valid."),
        new UnexpectedError(Result<object>.DefaultCode, "A result was never set."),
    ];
}
