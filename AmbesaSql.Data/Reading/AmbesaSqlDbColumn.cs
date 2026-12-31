using AmbesaSql.Protocol.Bodies;

namespace AmbesaSql.Data.Reading;

/// <summary>
/// A column of a result for GetColumnSchema: its name, position, .NET type, engine type, whether it may
/// be NULL, the decimals of a NUMBER:d, the n of a CHARACTER:n as its size and whether its values are long; no other size, nor the table and column it comes from.
/// </summary>
internal sealed class AmbesaSqlDbColumn : DbColumn
{
    private const int UNKNOWN_SIZE = -1;

    public AmbesaSqlDbColumn(StatementColumn column, int ordinal)
    {
        ColumnName = column.Name;
        ColumnOrdinal = ordinal;
        DataType = ColumnClrTypes.Of(column.Type);
        DataTypeName = column.Type;
        AllowDBNull = column.Nullable;
        NumericScale = ColumnClrTypes.ScaleOf(column.Type);
        ColumnSize = ColumnClrTypes.FixedLengthOf(column.Type) ?? UNKNOWN_SIZE;
        IsLong = ColumnClrTypes.IsLong(column.Type);
    }
}
