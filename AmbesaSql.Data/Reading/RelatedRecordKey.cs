using System.Text.Json;

namespace AmbesaSql.Data.Reading;

/// <summary>
/// The key of the record an ITEM column brings, for the typed reads of a foreign key: the engine
/// writes it first in the record, and the key of a record may be another related record. Any other value is left as it is.
/// </summary>
internal static class RelatedRecordKey
{
    public static JsonElement? Of(JsonElement? value)
    {
        JsonElement? key = value;
        while(key is { ValueKind: JsonValueKind.Object } record && record.EnumerateObject().Any())
        {
            key = record.EnumerateObject().First().Value;
        }
        return key;
    }
}
