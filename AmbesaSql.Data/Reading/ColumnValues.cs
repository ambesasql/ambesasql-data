using System.Text.Json;

namespace AmbesaSql.Data.Reading;

/// <summary>
/// The value of a column read from the JSON of its row: ValueOf gives string, decimal, bool,
/// DBNull, or the compact JSON text of an object or a list; GetFieldValue also converts to any type as QueryAsync does. A NULL in a
/// typed read is 22004, which asks for IsDBNull, and a value of another type is 42804 naming the column.
/// </summary>
internal static class ColumnValues
{
    public static object ValueOf(JsonElement? value) => value switch
    {
        null or { ValueKind: JsonValueKind.Null } => DBNull.Value,
        { ValueKind: JsonValueKind.String } text => text.GetString()!,
        { ValueKind: JsonValueKind.Number } number => number.TryGetDecimal(out decimal exact) ? exact : number.GetDouble(),
        { ValueKind: JsonValueKind.True } => true,
        { ValueKind: JsonValueKind.False } => false,
        JsonElement json => json.GetRawText()
    };

    public static bool IsNull(JsonElement? value) => value is null or { ValueKind: JsonValueKind.Null };

    public static JsonElement Present(JsonElement? value, string column) =>
        IsNull(value) ? throw new NullValueNotAllowedException($"The column {column} is NULL in this row; check IsDBNull before reading it with a type.") : value!.Value;

    public static string StringOf(JsonElement? value, string column)
    {
        JsonElement present = Present(value, column);
        return present.ValueKind == JsonValueKind.String ? present.GetString()!
            : present.ValueKind is JsonValueKind.Object or JsonValueKind.Array ? present.GetRawText()
            : throw Mismatch(column, present, "a text");
    }

    public static bool BooleanOf(JsonElement? value, string column)
    {
        JsonElement present = Present(value, column);
        return present.ValueKind is JsonValueKind.True or JsonValueKind.False ? present.GetBoolean() : throw Mismatch(column, present, "a boolean");
    }

    public static T FieldValueOf<T>(JsonElement? value, string column, JsonSerializerOptions options)
    {
        T converted;
        if(IsNull(value))
            converted = default(T) is null ? default! : throw new NullValueNotAllowedException($"The column {column} is NULL in this row, and {typeof(T).Name} cannot be null; check IsDBNull first.");
        else if(typeof(T) == typeof(object))
            converted = (T)ValueOf(value);
        else if(typeof(T) == typeof(JsonElement))
            converted = (T)(object)value!.Value.Clone();
        else if(typeof(T) == typeof(string))
            converted = (T)(object)StringOf(value, column);
        else
            converted = Deserialized<T>(value!.Value, column, options);
        return converted;
    }

    public static DatatypeMismatchException Mismatch(string column, JsonElement value, string wanted) =>
        new DatatypeMismatchException($"The column {column} has a {value.ValueKind.ToString().ToLowerInvariant()} in this row, which is not {wanted}.");

    private static T Deserialized<T>(JsonElement value, string column, JsonSerializerOptions options)
    {
        T converted;
        try
        {
            converted = value.Deserialize<T>(options)!;
        }
        catch(Exception failed) when (failed is JsonException or NotSupportedException or InvalidOperationException)
        {
            throw Mismatch(column, value, typeof(T).Name);
        }
        return converted;
    }
}
