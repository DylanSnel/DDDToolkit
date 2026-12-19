using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using DTS.DDD.Abstractions.Attributes;

namespace DTS.DDD.Results;

/// <summary>
/// The prefix and the name that the generic errors, such as <see cref="NotFound{T}"/>, put in their code for a type.
/// </summary>
public static class ErrorNames
{
    private const string ModuleMetadata = "DDD_Module";

    private static readonly ConcurrentDictionary<Type, (string? Prefix, string Name)> Cache = new();

    /// <summary>
    /// The prefix of the codes for <paramref name="type"/>: <see cref="ErrorNameAttribute.Prefix"/> on the type, then
    /// <see cref="ModuleAttribute.ErrorPrefix"/> of its assembly, then <see cref="ErrorCodePrefixAttribute"/> of its
    /// assembly, then the module's name. Null when the type sets no prefix and its assembly has none.
    /// </summary>
    public static string? PrefixOf(Type type) => Of(type).Prefix;

    /// <summary>
    /// The name of <paramref name="type"/> in a code: <see cref="ErrorNameAttribute.Name"/>, or the type's name in
    /// PascalCase without the suffix <c>Aggregate</c> (<c>SeatAggregate</c> gives <c>Seat</c>).
    /// </summary>
    public static string NameOf(Type type) => Of(type).Name;

    /// <summary>
    /// The name of <paramref name="type"/> in words, for an English message. The name from <see cref="ErrorNameAttribute"/>
    /// or the type's name without <c>Aggregate</c> is split before each capital: <c>RoleGrant</c> gives <c>role grant</c>.
    /// </summary>
    public static string WordsOf(Type type)
    {
        var name = type.GetCustomAttribute<ErrorNameAttribute>(inherit: true)?.Name ?? BareName(type);
        var builder = new StringBuilder(name.Length + 4);
        for (var index = 0; index < name.Length; index++)
        {
            if (!char.IsLetterOrDigit(name[index]))
            {
                builder.Append(' ');
                continue;
            }

            if (index > 0 && char.IsUpper(name[index]) && char.IsLetterOrDigit(name[index - 1]) && !char.IsUpper(name[index - 1]))
            {
                builder.Append(' ');
            }

            builder.Append(char.ToLowerInvariant(name[index]));
        }

        return builder.ToString();
    }

    /// <summary>
    /// The code for <paramref name="type"/> from <paramref name="shape"/>, in which <c>{0}</c> stands for the name:
    /// <c>CodeOf(typeof(SeatAggregate), "{0}.NotFound")</c> gives <c>Tenancy.Seat.NotFound</c>. The code has no
    /// prefix when the type has none.
    /// </summary>
    public static string CodeOf(Type type, string shape)
    {
        var (prefix, name) = Of(type);
        var code = string.Format(System.Globalization.CultureInfo.InvariantCulture, shape, name);
        return prefix is null ? code : prefix + "." + code;
    }

    /// <summary>
    /// The code of an <see cref="ErrorCodeAttribute"/> in <paramref name="assembly"/>, as the generator writes it: the
    /// prefix of the assembly, a dot and <paramref name="code"/>. <c>CodeOf(stock, "Item.OutOfStock")</c> gives
    /// <c>Stock.Item.OutOfStock</c> for an assembly of the module Stock. The code stays as it is when the assembly has no
    /// prefix.
    /// </summary>
    public static string CodeOf(Assembly assembly, string code)
        => ModulePrefixOf(assembly) is { } prefix && !string.IsNullOrWhiteSpace(prefix) ? prefix.Trim() + "." + code : code;

    /// <summary>
    /// A name as one part of a code: the letters and digits as they are, in PascalCase. A hyphen in the name stays, because it
    /// separates two concepts. <c>Site Diary</c> gives <c>SiteDiary</c>, and <c>TimeZone-NotSet</c> stays as it is.
    /// </summary>
    public static string CodePart(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var character in name.Trim())
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
            else if (character == '-' && builder.Length > 0 && builder[builder.Length - 1] != '-')
            {
                builder.Append('-');
            }
        }

        return builder.ToString().TrimEnd('-');
    }

    private static (string? Prefix, string Name) Of(Type type)
        => Cache.GetOrAdd(type, static type =>
        {
            var named = type.GetCustomAttribute<ErrorNameAttribute>(inherit: true);
            var name = named?.Name ?? DefaultName(type);
            var prefix = named?.Prefix ?? ModulePrefixOf(type.Assembly);
            return (string.IsNullOrWhiteSpace(prefix) ? null : prefix.Trim(), name);
        });

    private static string DefaultName(Type type) => CodePart(BareName(type));

    private static string BareName(Type type)
    {
        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        if (tick >= 0)
        {
            name = name[..tick];
        }

        if (name.Length > "Aggregate".Length && name.EndsWith("Aggregate", StringComparison.Ordinal))
        {
            name = name[..^"Aggregate".Length];
        }

        return name;
    }

    private static string? ModulePrefixOf(Assembly assembly)
    {
        var module = assembly.GetCustomAttribute<ModuleAttribute>();
        if (module?.ErrorPrefix is { } modulePrefix)
        {
            return modulePrefix;
        }

        if (assembly.GetCustomAttribute<ErrorCodePrefixAttribute>() is { } declared)
        {
            return declared.Prefix;
        }

        if (module is not null)
        {
            return CodePart(module.Name);
        }

        var built = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(static metadata => metadata.Key == ModuleMetadata && !string.IsNullOrWhiteSpace(metadata.Value));
        return built is null ? null : CodePart(built.Value!);
    }
}
