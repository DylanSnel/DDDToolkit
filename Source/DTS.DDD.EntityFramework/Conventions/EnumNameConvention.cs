using DTS.DDD.Abstractions.Attributes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DTS.DDD.EntityFramework.Conventions;

/// <summary>
/// Stores an enum property of an entity or a value object as the name of its value, such as <c>Finished</c>, with a maximum
/// length of the longest name.
/// The convention skips a property that has a value converter or a column type of its own, an enum marked
/// <see cref="StoredAsNumberAttribute"/>, and a <see cref="FlagsAttribute"/> enum, whose combined values have no single
/// name.
/// </summary>
public sealed class EnumNameConvention : IModelFinalizingConvention
{
    /// <inheritdoc />
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            StoreEnumsByName(entityType);
        }
    }

    private static void StoreEnumsByName(IConventionTypeBase type)
    {
        foreach (var property in type.GetDeclaredProperties())
        {
            var enumType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            if (!enumType.IsEnum
                || enumType.IsDefined(typeof(StoredAsNumberAttribute), inherit: false)
                || enumType.IsDefined(typeof(FlagsAttribute), inherit: false)
                || property.GetValueConverter() is not null
                || property.GetProviderClrType() is not null
                || property.GetColumnType() is not null)
            {
                continue;
            }

            var converter = (ValueConverter)Activator.CreateInstance(typeof(EnumToStringConverter<>).MakeGenericType(enumType))!;
            property.Builder.HasConversion(converter);
            if (property.GetMaxLength() is null)
            {
                property.Builder.HasMaxLength(Enum.GetNames(enumType).Max(name => name.Length));
            }
        }

        foreach (var complexProperty in type.GetDeclaredComplexProperties())
        {
            StoreEnumsByName(complexProperty.ComplexType);
        }
    }
}
