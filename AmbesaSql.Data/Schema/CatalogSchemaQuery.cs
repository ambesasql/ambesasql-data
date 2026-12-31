using System.Globalization;

namespace AmbesaSql.Data.Schema;

/// <summary>
/// A collection of the catalog: its view of INFORMATION_SCHEMA with its columns as they are, with the
/// objects of every database the session sees, and each restriction given as a parameter on its column, never in the text of the SQL.
/// </summary>
internal static class CatalogSchemaQuery
{
    public static async Task<DataTable> RunAsync(AmbesaSqlConnection connection, SchemaCollection collection, string?[] restrictions, CancellationToken cancellationToken)
    {
        await using AmbesaSqlCommand command = new AmbesaSqlCommand(string.Empty, connection);
        List<string> conditions = new List<string>();
        for(int position = 0; position < restrictions.Length; position++)
        {
            if(restrictions[position] is string value)
            {
                string parameterName = "restriction" + (position + 1).ToString(CultureInfo.InvariantCulture);
                conditions.Add($"{collection.Restrictions[position]} = @{parameterName}");
                command.Parameters.Add(new AmbesaSqlParameter(parameterName, value));
            }
        }
        command.CommandText = $"SELECT * FROM INFORMATION_SCHEMA.{collection.View}" + (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions));
        await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        DataTable table = new DataTable(collection.Name) { Locale = CultureInfo.InvariantCulture };
        foreach(DbColumn column in reader.GetColumnSchema())
            table.Columns.Add(column.ColumnName, column.DataType!);
        object[] values = new object[reader.FieldCount];
        while(await reader.ReadAsync(cancellationToken))
        {
            reader.GetValues(values);
            table.Rows.Add(values);
        }
        return table;
    }
}
