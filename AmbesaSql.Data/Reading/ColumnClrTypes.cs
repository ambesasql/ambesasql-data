namespace AmbesaSql.Data.Reading;

/// <summary>
/// The .NET type of each engine type of a column, as SqlClient gives them: NUMBER decimal, FLOAT double, DATE DateTime at midnight, TIME
/// TimeSpan, TIMESTAMP DateTimeOffset, GUID Guid, BLOB byte[], VECTOR float[], GEOGRAPHY:POINT AmbesaSqlGeographyPoint and each shape its class (GEOGRAPHY, of any shape, AmbesaSqlGeography), BOOLEAN bool, and string for TEXT, PASSWORD, INTERVAL, JSON, the relations,
/// the lists and a type the provider does not know, whose values are read as their JSON.
/// </summary>
internal static class ColumnClrTypes
{
    private const string LIST_SUFFIX = " ARRAY";

    public static Type Of(string engineType) => BaseOf(engineType) switch
    {
        "NUMBER" => typeof(decimal),
        "FLOAT" => typeof(double),
        "BOOLEAN" => typeof(bool),
        "DATE" => typeof(DateTime),
        "TIME" => typeof(TimeSpan),
        "TIMESTAMP" => typeof(DateTimeOffset),
        "GUID" => typeof(Guid),
        "BLOB" => typeof(byte[]),
        "VECTOR" => typeof(float[]),
        "GEOGRAPHY" => GeographyClrType(engineType),
        _ => typeof(string)
    };

    /// <summary>The d of NUMBER:d, or null for any other type.</summary>
    public static int? ScaleOf(string engineType) =>
        BaseOf(engineType) == "NUMBER" && engineType.Length > "NUMBER:".Length && int.TryParse(engineType["NUMBER:".Length..], out int scale) ? scale : null;

    /// <summary>The n of CHARACTER:n, a CHAR(n) of the result, or null for any other type.</summary>
    public static int? FixedLengthOf(string engineType) =>
        BaseOf(engineType) == "CHARACTER" && engineType.Length > "CHARACTER:".Length && int.TryParse(engineType["CHARACTER:".Length..], out int length) ? length : null;

    /// <summary>A long value, as GetSchemaTable says it: a text without a fixed length, a JSON, a BLOB or a list.</summary>
    public static bool IsLong(string engineType) => BaseOf(engineType) is "TEXT" or "JSON" or "BLOB" or "ARRAY";


    private static Type GeographyClrType(string engineType) => engineType switch
    {
        "GEOGRAPHY:POINT" => typeof(AmbesaSqlGeographyPoint),
        "GEOGRAPHY:LINESTRING" => typeof(AmbesaSqlGeographyLineString),
        "GEOGRAPHY:POLYGON" => typeof(AmbesaSqlGeographyPolygon),
        "GEOGRAPHY:MULTIPOINT" => typeof(AmbesaSqlGeographyMultiPoint),
        "GEOGRAPHY:MULTILINESTRING" => typeof(AmbesaSqlGeographyMultiLineString),
        "GEOGRAPHY:MULTIPOLYGON" => typeof(AmbesaSqlGeographyMultiPolygon),
        "GEOGRAPHY:GEOMETRYCOLLECTION" => typeof(AmbesaSqlGeographyCollection),
        _ => typeof(AmbesaSqlGeography)
    };
    private static string BaseOf(string engineType) => engineType.EndsWith(LIST_SUFFIX, StringComparison.Ordinal) ? "ARRAY" : engineType.Split(':', '(')[0];
}
