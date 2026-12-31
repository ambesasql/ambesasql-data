using System.Text.Json;
using AmbesaSql.Protocol.Bodies;

namespace AmbesaSql.Data.Reading;

/// <summary>
/// The columns of a result, as the columns of its STATEMENT give them, also without rows:
/// the first-level properties of each row, in their order, found by name without telling capitals apart, each with its engine type and
/// whether it may be NULL.
/// </summary>
internal sealed class ResultColumns
{
    public static readonly ResultColumns None = new ResultColumns([]);

    private readonly IReadOnlyList<StatementColumn> Columns;
    private readonly Dictionary<string, int> OrdinalsByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

    private ResultColumns(IReadOnlyList<StatementColumn> columns)
    {
        Columns = columns;
        for(int ordinal = 0; ordinal < columns.Count; ordinal++)
            OrdinalsByName.TryAdd(columns[ordinal].Name, ordinal);
    }

    public int Count => Columns.Count;

    public IReadOnlyList<StatementColumn> All => Columns;

    public static ResultColumns Of(IReadOnlyList<StatementColumn>? columns) => columns is null ? None : new ResultColumns(columns);

    public string NameAt(int ordinal) => At(ordinal).Name;

    public Type TypeAt(int ordinal) => ColumnClrTypes.Of(At(ordinal).Type);

    public string DataTypeNameAt(int ordinal) => At(ordinal).Type;

    public int OrdinalOf(string name) => OrdinalsByName.TryGetValue(name, out int ordinal) ? ordinal
        : throw new InvalidArgumentValueException("GetOrdinal", $"the result has no column {name}; its columns are {string.Join(", ", Columns.Select(column => column.Name))}.");

    /// <summary>The value of a column in a row, or null when the row does not have it.</summary>
    public JsonElement? ValueIn(JsonElement row, int ordinal) => row.TryGetProperty(NameAt(ordinal), out JsonElement value) ? value : null;

    private StatementColumn At(int ordinal) => ordinal >= 0 && ordinal < Columns.Count ? Columns[ordinal]
        : throw new InvalidArgumentValueException("ordinal", $"the result has {Columns.Count} columns, so there is no column {ordinal}.");
}
