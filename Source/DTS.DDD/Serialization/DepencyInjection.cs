using DTS.DDD.Initialization;
using DTS.DDD.Serialization.Converters;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DTS.DDD.Serialization;

/// <summary>Registration of the System.Text.Json integration. (The type name's typo is historical: it is public API.)</summary>
public static class DepencyInjection
{
    /// <summary>
    /// Adds the DDDToolkit converters to <see cref="DDDJsonSettings.DefaultSettings"/>. A single value object and a
    /// strongly typed id serialize as the value they wrap. The JSON leaves out the members with <c>[Internal]</c>.
    /// The converters block direct deserialization of always valid twins. A second call adds no converter again.
    /// </summary>
    /// <param name="builder">The DDDToolkit builder.</param>
    /// <param name="jsonOptions">Optional further configuration, applied after the converters are in place.</param>
    /// <example>
    /// <code>
    /// services.AddDDDToolkit(ddd => ddd.AddJsonSerialization());
    /// // and, for ASP.NET Core:
    /// services.ConfigureHttpJsonOptions(o => o.SerializerOptions.AddDDDToolkitConverters());
    /// </code>
    /// </example>
    public static IDDDBuilder AddJsonSerialization(this IDDDBuilder builder, Action<JsonSerializerOptions>? jsonOptions = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var settings = DDDJsonSettings.DefaultSettings;
        settings.AddDDDToolkitConverters();
        jsonOptions?.Invoke(settings);

        return builder;
    }

    /// <summary>
    /// Adds the DDDToolkit converters to any <see cref="JsonSerializerOptions"/> - the ASP.NET Core options,
    /// an HTTP client's, a message bus'. Idempotent: a converter already present is not added again, so this
    /// does not throw on options that were only ever configured through this method.
    /// <para>
    /// The JSON leaves out the members with <c>[Internal]</c> of a value object, an entity and an id, such as
    /// <c>IsValidated</c>.
    /// </para>
    /// </summary>
    public static JsonSerializerOptions AddDDDToolkitConverters(this JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Order matters: the block converter must get first refusal on always valid twins, which the
        // factory would otherwise happily deserialize.
        AddOnce<BlockAlwaysValidSerialization>(options);
        AddOnce<SingleValueObjectConverterFactory>(options);

        if (options.TypeInfoResolver is not InternalMemberResolver)
        {
            options.TypeInfoResolver = new InternalMemberResolver(options.TypeInfoResolver);
        }

        return options;
    }

    private static void AddOnce<TConverter>(JsonSerializerOptions options)
        where TConverter : JsonConverter, new()
    {
        foreach (var converter in options.Converters)
        {
            if (converter is TConverter)
            {
                return;
            }
        }

        options.Converters.Add(new TConverter());
    }
}

/// <summary>The <see cref="JsonSerializerOptions"/> instance <c>AddJsonSerialization</c> configures.</summary>
public static class DDDJsonSettings
{
    /// <summary>
    /// Shared options configured by <see cref="DepencyInjection.AddJsonSerialization"/>. Replace it before
    /// calling that method if you want to start from your own defaults.
    /// </summary>
    public static JsonSerializerOptions DefaultSettings { get; set; } = new();
}
