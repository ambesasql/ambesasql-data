namespace AmbesaSql.Data;

/// <summary>
/// The types of AmbesaSQL for a parameter that have no <see cref="System.Data.DbType"/>, as
/// NpgsqlDbType: set on <see cref="AmbesaSqlParameter.AmbesaSqlDbType"/>, the value is converted to what the engine reads for that type.
/// </summary>
public enum AmbesaSqlDbType
{
    /// <summary>A text.</summary>
    Text,

    /// <summary>An exact number, as decimal; the column gives its scale (NUMBER:n).</summary>
    Number,

    /// <summary>The text of a PASSWORD column, which the engine hashes.</summary>
    Password,

    /// <summary>A relation ITEM: its key, or the object of the related record, as it is.</summary>
    Item,

    /// <summary>A list ARRAY, from any list but a text.</summary>
    Array,

    /// <summary>A JSON column: a JsonElement, a JsonNode, a dictionary, an object of a class, or a text read as JSON.</summary>
    Json,

    /// <summary>A BLOB, from a byte array.</summary>
    Blob
}
