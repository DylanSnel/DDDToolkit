namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Gives an error record its code and its English message. The generator overrides <c>Code</c>, <c>Message</c> and
/// <c>Arguments</c> of the record, so the record declares only its data:
/// <code>
/// [ErrorCode("Item.OutOfStock", "Only {Available} left of {Sku}.")]
/// public sealed partial record OutOfStock(string Sku, int Available) : ConflictError;
/// </code>
/// <para>
/// A code has the form <c>context.type.error</c>. The context is the module, and the generator puts its prefix in
/// front, so the record above has the code <c>Stock.Item.OutOfStock</c> in the module <c>Stock</c>. Write the type
/// and the error, such as <c>Item.OutOfStock</c>. An error about no one type has only the error, such as
/// <c>not-permitted</c>. The prefix is <c>ErrorPrefix</c> of <c>[assembly: Module]</c>, then
/// <c>[assembly: ErrorCodePrefix]</c>, then the module's name. A project without a prefix is
/// diagnostic DDD00127. A code that starts with the prefix is diagnostic DDD00128.
/// </para>
/// <para>
/// The record is a <c>partial record</c> that derives from <c>DTS.DDD.Results.Error</c>, directly or through one of
/// the five kinds. Each placeholder in the message, such as <c>{Available}</c>, names a property of the record. The
/// generator fills it in with the invariant culture. A placeholder may carry a format, such as <c>{Price:0.00}</c>.
/// </para>
/// <para>
/// <c>Arguments</c> holds every public instance property that the record declares, by its name. A localizer fills
/// its translated template from them. <c>Field = "sku"</c> on the attribute adds the argument <c>Field</c> with that
/// value.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ErrorCodeAttribute : Attribute
{
    /// <param name="code">The code after the prefix of the module, such as <c>Item.OutOfStock</c>.</param>
    /// <param name="message">The English message, with a placeholder for each property it shows.</param>
    public ErrorCodeAttribute(string code, string message)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("An error code cannot be empty.", nameof(code));
        }

        Code = code;
        Message = message ?? throw new ArgumentNullException(nameof(message));
    }

    /// <summary>The stable code.</summary>
    public string Code { get; }

    /// <summary>The English message with its placeholders.</summary>
    public string Message { get; }

    /// <summary>
    /// The input that the error is about, such as <c>slug</c>. The generator adds it to <c>Arguments</c> under
    /// <c>Error.FieldArgument</c>, so <c>Error.Field</c> returns it and a form shows the message under that input.
    /// The default is <see langword="null"/>: the error names no input.
    /// </summary>
    public string? Field { get; set; }
}
