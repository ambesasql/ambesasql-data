using System.Collections;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace AmbesaSql.Data.Parameters;

/// <summary>
/// The value of a parameter converted for its <see cref="AmbesaSqlDbType"/>: Text and Password as
/// text, Number as decimal, Json as JSON (a text is read as JSON; also a dictionary or an object of a class), Item as it is, Array as a list and Blob as byte[]. What does not convert is 42804.
/// </summary>
internal static class AmbesaSqlDbTypeValues
{
    public static object Of(AmbesaSqlParameter parameter, AmbesaSqlDbType type)
    {
        object value = parameter.Value!;
        object? converted;
        try
        {
            converted = type switch
            {
                AmbesaSqlDbType.Text or AmbesaSqlDbType.Password => Convert.ToString(value, CultureInfo.InvariantCulture),
                AmbesaSqlDbType.Number => Convert.ToDecimal(value, CultureInfo.InvariantCulture),
                AmbesaSqlDbType.Json => value is string text ? JsonDocument.Parse(text).RootElement.Clone()
                    : value is JsonElement or JsonNode or IDictionary or IReadOnlyDictionary<string, object?> || IsObjectOfAClass(value) ? value : null,
                AmbesaSqlDbType.Array => value is IEnumerable and not string and not byte[] ? value : null,
                AmbesaSqlDbType.Blob => value as byte[],
                _ => value
            };
        }
        catch(Exception failed) when (failed is FormatException or InvalidCastException or OverflowException or JsonException)
        {
            converted = null;
        }
        return converted ?? throw DbTypeValues.Mismatch(parameter, $"AmbesaSqlDbType.{type}");
    }

    private static bool IsObjectOfAClass(object value)
    {
        bool isObject;
        try
        {
            isObject = value is not (string or IEnumerable) && JsonSerializerOptions.Default.GetTypeInfo(value.GetType()).Kind == JsonTypeInfoKind.Object;
        }
        catch(Exception unreadable) when (unreadable is NotSupportedException or InvalidOperationException)
        {
            isObject = false;
        }
        return isObject;
    }
}
