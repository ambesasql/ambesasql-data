using System.Globalization;
using System.Text.Json;

namespace AmbesaSql.Data.Reading;

/// <summary>
/// The value of a column in the .NET type of its column, as GetValue gives it: a text column gives
/// the text of a number or a boolean (a path inside a JSON column) and the JSON of an object or a list; a date, a time and an instant are
/// read from their ISO 8601 text, a BLOB from its base64. NULL is DBNull, and a value that is not of its type is 42804 naming the column.
/// </summary>
internal static class ValuesOfTheirType
{
    public static object ValueOf(JsonElement? value, Type type, string column) =>
        ColumnValues.IsNull(value) ? DBNull.Value
            : type == typeof(string) ? TextOf(value, column)
            : type == typeof(decimal) ? TypedColumnValues.DecimalOf(value, column)
            : type == typeof(double) ? TypedColumnValues.DoubleOf(value, column)
            : type == typeof(bool) ? ColumnValues.BooleanOf(value, column)
            : type == typeof(DateTime) ? Parsed(value, column, "a date", (string text, out DateTime read) => DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out read))
            : type == typeof(TimeSpan) ? Parsed(value, column, "a time", (string text, out TimeSpan read) => TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out read))
            : type == typeof(DateTimeOffset) ? Parsed(value, column, "an instant", (string text, out DateTimeOffset read) => DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out read))
            : type == typeof(Guid) ? TypedColumnValues.GuidOf(value, column)
            : type == typeof(byte[]) ? TypedColumnValues.BytesOf(value, column)
            : type == typeof(float[]) ? TypedColumnValues.VectorOf(value, column)
            : typeof(AmbesaSqlGeography).IsAssignableFrom(type) ? TypedColumnValues.GeographyOf(value, type, column)
            : ColumnValues.ValueOf(value);

    /// <summary>The text of any value: a text as it is, a number as its JSON (in invariant), a boolean as true or false, an object or a list as its JSON.</summary>
    public static string TextOf(JsonElement? value, string column)
    {
        JsonElement present = ColumnValues.Present(value, column);
        return present.ValueKind switch
        {
            JsonValueKind.String => present.GetString()!,
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => present.GetRawText()
        };
    }

    /// <summary>The JSON text of a value of a JSON column, compact: an object, a list, "a text" with its quotes, a number, true or false.</summary>
    public static string JsonTextOf(JsonElement? value, string column) => ColumnValues.Present(value, column).GetRawText();

    private delegate bool Parsing<T>(string text, out T read);

    private static object Parsed<T>(JsonElement? value, string column, string wanted, Parsing<T> parsing) where T : notnull
    {
        JsonElement present = ColumnValues.Present(value, column);
        return present.ValueKind == JsonValueKind.String && parsing(present.GetString()!, out T read) ? read : throw ColumnValues.Mismatch(column, present, wanted);
    }
}
