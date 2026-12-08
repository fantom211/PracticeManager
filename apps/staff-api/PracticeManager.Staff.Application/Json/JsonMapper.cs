using System.Globalization;
using System.Text.Json;

namespace PracticeManager.Staff.Application.Json;

/// <summary>Small reflection mapper used by the generic reference CRUD endpoints.</summary>
public static class JsonMapper
{
    public static void Apply(JsonElement body, object target, params string[] skip)
    {
        if (body.ValueKind != JsonValueKind.Object) throw Errors.BadRequest("Ожидается JSON-объект");
        var skipped = new HashSet<string>(skip, StringComparer.OrdinalIgnoreCase);
        foreach (var property in target.GetType().GetProperties())
        {
            if (!property.CanWrite || skipped.Contains(property.Name)) continue;
            var json = body.EnumerateObject().FirstOrDefault(p =>
                string.Equals(p.Name, ToCamel(property.Name), StringComparison.OrdinalIgnoreCase));
            if (json.Value.ValueKind == JsonValueKind.Undefined) continue;
            var value = Convert(json.Value, property.PropertyType);
            property.SetValue(target, value);
        }
    }

    public static string String(JsonElement body, string name, string? fallback = null)
    {
        var optional = OptionalString(body, name);
        if (optional is not null) return optional;
        if (fallback is not null) return fallback;
        throw Errors.BadRequest($"Обязательное поле {name} отсутствует");
    }

    public static string? OptionalString(JsonElement body, string name)
        => body.ValueKind == JsonValueKind.Object && body.TryGetProperty(name, out var value)
           && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    public static Guid Guid(JsonElement body, string name)
    {
        var text = String(body, name);
        return System.Guid.TryParse(text, out var id) ? id : throw Errors.BadRequest($"Некорректный GUID в поле {name}");
    }

    public static List<Guid> GuidList(JsonElement body, string name)
    {
        if (body.ValueKind != JsonValueKind.Object || !body.TryGetProperty(name, out var array)
            || array.ValueKind != JsonValueKind.Array) return [];
        return array.EnumerateArray().Select(v =>
            System.Guid.TryParse(v.GetString(), out var id) ? id : throw Errors.BadRequest($"Некорректный GUID в массиве {name}")).ToList();
    }

    public static int Int(JsonElement body, string name, int fallback = 0)
    {
        if (body.ValueKind == JsonValueKind.Object && body.TryGetProperty(name, out var value)
            && value.TryGetInt32(out var result)) return result;
        return fallback;
    }

    private static string ToCamel(string name)
        => name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];

    private static object? Convert(JsonElement element, Type type)
    {
        var nullable = Nullable.GetUnderlyingType(type);
        if (nullable is not null)
            return element.ValueKind == JsonValueKind.Null ? null : Convert(element, nullable);
        if (element.ValueKind == JsonValueKind.Null) return null;

        if (type == typeof(string)) return element.ValueKind == JsonValueKind.String
            ? element.GetString() : element.ToString();
        if (type == typeof(Guid)) return System.Guid.TryParse(element.GetString(), out var id)
            ? id : throw Errors.BadRequest("Некорректный GUID");
        if (type == typeof(int)) return element.TryGetInt32(out var i) ? i : throw Errors.BadRequest("Ожидается целое число");
        if (type == typeof(bool)) return element.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? element.GetBoolean() : throw Errors.BadRequest("Ожидается логическое значение");
        if (type == typeof(DateOnly))
        {
            var text = element.GetString() ?? string.Empty;
            return DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? d : throw Errors.BadRequest("Ожидается дата в формате yyyy-MM-dd");
        }
        if (type == typeof(DateTimeOffset))
        {
            var text = element.GetString() ?? string.Empty;
            return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto)
                ? dto : throw Errors.BadRequest("Ожидается дата и время ISO 8601");
        }
        if (type.IsEnum)
        {
            var text = element.GetString() ?? string.Empty;
            return Enum.TryParse(type, text, true, out var value)
                ? value : throw Errors.BadRequest($"Недопустимое значение перечисления {text}");
        }
        throw Errors.BadRequest($"Неподдерживаемый тип поля {type.Name}");
    }
}
