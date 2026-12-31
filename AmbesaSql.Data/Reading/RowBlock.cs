using System.Text.Json;

namespace AmbesaSql.Data.Reading;

/// <summary>A block of up to 100 rows of a result, the JSON array of a ROWS, read one row after another; disposing it frees its document.</summary>
internal sealed class RowBlock : IDisposable
{
    private readonly JsonDocument Document;
    private int Index = -1;

    private RowBlock(JsonDocument document)
    {
        Document = document;
    }

    public int Count => Document.RootElement.GetArrayLength();

    /// <summary>The row the reader is on, or null before the first and after the last.</summary>
    public JsonElement? Current => Index >= 0 && Index < Count ? Document.RootElement[Index] : null;

    /// <summary>The first row of the block, whose first-level properties are the columns of its result.</summary>
    public JsonElement? First => Count > 0 ? Document.RootElement[0] : null;

    public static RowBlock Of(string rows) => new RowBlock(JsonDocument.Parse(rows));

    public bool MoveNext()
    {
        if(Index < Count)
            Index++;
        return Index < Count;
    }

    public void Dispose() => Document.Dispose();
}
