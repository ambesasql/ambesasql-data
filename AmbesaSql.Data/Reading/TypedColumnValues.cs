using System.Globalization;
using System.Text.Json;

namespace AmbesaSql.Data.Reading;

/// <summary>
/// The typed reads of a column from its JSON: the numbers to their type, a date from its ISO 8601 text, a GUID from its text, the base64 of a
/// BLOB to its bytes and a character from a text of one; NULL is 22004 and a value of another type 42804.
/// </summary>
internal static class TypedColumnValues
{
    public static decimal DecimalOf(JsonElement? value, string column) =>
        Number(value, column, "a decimal number", (JsonElement number, out decimal read) => number.TryGetDecimal(out read));

    public static double DoubleOf(JsonElement? value, string column) =>
        Number(value, column, "a number", (JsonElement number, out double read) => number.TryGetDouble(out read));

    public static long Int64Of(JsonElement? value, string column) =>
        Number(value, column, "a whole number of 64 bits", (JsonElement number, out long read) => number.TryGetInt64(out read));

    public static int Int32Of(JsonElement? value, string column) =>
        Number(value, column, "a whole number of 32 bits", (JsonElement number, out int read) => number.TryGetInt32(out read));

    public static short Int16Of(JsonElement? value, string column) =>
        Number(value, column, "a whole number of 16 bits", (JsonElement number, out short read) => number.TryGetInt16(out read));

    public static byte ByteOf(JsonElement? value, string column) =>
        Number(value, column, "a byte", (JsonElement number, out byte read) => number.TryGetByte(out read));

    /// <summary>The day and the hour as written, without the offset; one in UTC (Z) says so in its Kind, so that it goes back as the same instant.</summary>
    public static DateTime DateTimeOf(JsonElement? value, string column) =>
        Text(value, column, "a date", (string text, out DateTime read) =>
        {
            bool parsed = DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset instant);
            read = text.EndsWith('Z') ? instant.UtcDateTime : instant.DateTime;
            return parsed;
        });

    public static Guid GuidOf(JsonElement? value, string column) => Text(value, column, "a GUID", (string text, out Guid read) => Guid.TryParse(text, out read));

    public static char CharOf(JsonElement? value, string column) => Text(value, column, "one character", (string text, out char read) =>
    {
        read = text.Length == 1 ? text[0] : default;
        return text.Length == 1;
    });

    public static byte[] BytesOf(JsonElement? value, string column)
    {
        JsonElement present = ColumnValues.Present(value, column);
        return present.ValueKind == JsonValueKind.String && present.TryGetBytesFromBase64(out byte[]? bytes) ? bytes : throw ColumnValues.Mismatch(column, present, "the base64 of a BLOB");
    }

    /// <summary>The float32 elements of a VECTOR, which the row brings as a list of numbers.</summary>
    public static float[] VectorOf(JsonElement? value, string column)
    {
        JsonElement present = ColumnValues.Present(value, column);
        bool isListOfNumbers = present.ValueKind == JsonValueKind.Array && present.EnumerateArray().All(element => element.ValueKind == JsonValueKind.Number);
        return isListOfNumbers ? present.EnumerateArray().Select(element => element.GetSingle()).ToArray() : throw ColumnValues.Mismatch(column, present, "the list of numbers of a VECTOR");
    }

    /// <summary>The value of a geographic column in its class (<paramref name="type"/>), which the row brings as its GeoJSON.</summary>
    public static AmbesaSqlGeography GeographyOf(JsonElement? value, Type type, string column)
    {
        JsonElement present = ColumnValues.Present(value, column);
        AmbesaSqlGeography? shape;
        try
        {
            shape = present.Deserialize(type) as AmbesaSqlGeography;
        }
        catch(JsonException)
        {
            shape = null;
        }
        return shape ?? throw ColumnValues.Mismatch(column, present, $"the GeoJSON of a {type.Name}");
    }

    private delegate bool Reading<TSource, TValue>(TSource source, out TValue read);

    private static T Number<T>(JsonElement? value, string column, string wanted, Reading<JsonElement, T> reading)
    {
        JsonElement present = ColumnValues.Present(value, column);
        return present.ValueKind == JsonValueKind.Number && reading(present, out T read) ? read : throw ColumnValues.Mismatch(column, present, wanted);
    }

    private static T Text<T>(JsonElement? value, string column, string wanted, Reading<string, T> reading)
    {
        JsonElement present = ColumnValues.Present(value, column);
        return present.ValueKind == JsonValueKind.String && reading(present.GetString()!, out T read) ? read : throw ColumnValues.Mismatch(column, present, wanted);
    }
}
