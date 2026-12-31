namespace AmbesaSql.Data.Reading;

/// <summary>The DataTable of GetSchemaTable, one row per column of GetColumnSchema, with the columns of ADO.NET that it fills.</summary>
internal static class ReaderSchemaTable
{
    public static DataTable Of(IReadOnlyList<DbColumn> columns)
    {
        DataTable table = new DataTable("SchemaTable");
        table.Columns.Add(SchemaTableColumn.ColumnName, typeof(string));
        table.Columns.Add(SchemaTableColumn.ColumnOrdinal, typeof(int));
        table.Columns.Add(SchemaTableColumn.ColumnSize, typeof(int));
        table.Columns.Add(SchemaTableColumn.NumericScale, typeof(short));
        table.Columns.Add(SchemaTableColumn.DataType, typeof(Type));
        table.Columns.Add("DataTypeName", typeof(string));
        table.Columns.Add(SchemaTableColumn.AllowDBNull, typeof(bool));
        table.Columns.Add(SchemaTableColumn.IsLong, typeof(bool));
        foreach(DbColumn column in columns)
        {
            table.Rows.Add(column.ColumnName, column.ColumnOrdinal, column.ColumnSize, column.NumericScale is int scale ? (object)(short)scale : DBNull.Value,
                column.DataType, column.DataTypeName, column.AllowDBNull, column.IsLong);
        }
        return table;
    }
}
