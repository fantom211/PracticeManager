using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PracticeManager.Api.Domain.Entities;

namespace PracticeManager.Api.Data;

/// <summary>
/// Maps the student model onto the schema owned by the staff API. Both services then read and
/// write the same PostgreSQL tables, so teacher decisions and student actions are visible
/// immediately on the other side without a synchronization service.
/// </summary>
internal static class SharedSchemaMapping
{
    public static void Apply(ModelBuilder modelBuilder)
    {
        // The staff schema stores document sizes as integer.
        modelBuilder.Entity<DocumentVersion>()
            .Property(x => x.SizeBytes)
            .HasConversion(new ValueConverter<long, int>(value => (int)value, value => value));

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();
            if (tableName != null)
            {
                entityType.SetTableName(ToSnakeCase(tableName));
            }

            foreach (var property in entityType.GetProperties())
            {
                if (property.IsShadowProperty())
                {
                    continue;
                }

                property.SetColumnName(ToSnakeCase(property.Name));

                var valueType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (!valueType.IsEnum)
                {
                    continue;
                }

                var converterType = property.ClrType == valueType
                    ? typeof(CamelCaseEnumConverter<>).MakeGenericType(valueType)
                    : typeof(NullableCamelCaseEnumConverter<>).MakeGenericType(valueType);
                property.SetValueConverter((ValueConverter)Activator.CreateInstance(converterType)!);
            }
        }

        modelBuilder.Entity<Curriculum>(entity =>
        {
            entity.ToTable("curriculum_plans");
            entity.Property(x => x.Name).HasColumnName("academic_year");
        });

        modelBuilder.Entity<PracticeTypeDocumentType>()
            .ToTable("practice_type_document_requirements");

        modelBuilder.Entity<ProfessionalModule>()
            .Property(x => x.CurriculumId)
            .HasColumnName("specialty_id");

        modelBuilder.Entity<CurriculumPractice>(entity =>
        {
            entity.Property(x => x.TotalHours).HasColumnName("hours");
            entity.Property(x => x.Order).HasColumnName("sort_order");
        });
    }

    private static string ToSnakeCase(string value)
    {
        var builder = new StringBuilder(value.Length + 8);
        for (var index = 0; index < value.Length; index++)
        {
            var current = value[index];
            if (char.IsUpper(current))
            {
                if (index > 0 && (char.IsLower(value[index - 1]) ||
                                  (index + 1 < value.Length && char.IsLower(value[index + 1]))))
                {
                    builder.Append('_');
                }

                builder.Append(char.ToLowerInvariant(current));
            }
            else
            {
                builder.Append(current);
            }
        }

        return builder.ToString();
    }
}

internal static class EnumText
{
    public static string ToCamel<TEnum>(TEnum value) where TEnum : struct, Enum
    {
        var text = value.ToString();
        return text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text[1..];
    }

    public static TEnum FromCamel<TEnum>(string value) where TEnum : struct, Enum
    {
        foreach (var candidate in Enum.GetValues<TEnum>())
        {
            if (string.Equals(ToCamel(candidate), value, StringComparison.Ordinal))
            {
                return candidate;
            }
        }

        return (TEnum)Enum.Parse(typeof(TEnum), value, ignoreCase: true);
    }
}

internal sealed class CamelCaseEnumConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => EnumText.ToCamel(value),
    value => EnumText.FromCamel<TEnum>(value))
    where TEnum : struct, Enum;

internal sealed class NullableCamelCaseEnumConverter<TEnum>() : ValueConverter<TEnum?, string?>(
    value => value == null ? null : EnumText.ToCamel(value.Value),
    value => value == null ? null : EnumText.FromCamel<TEnum>(value))
    where TEnum : struct, Enum;
