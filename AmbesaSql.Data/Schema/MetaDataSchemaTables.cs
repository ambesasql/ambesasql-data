using System.Globalization;

namespace AmbesaSql.Data.Schema;

/// <summary>
/// The collections of GetSchema that describe the others and the words of the engine, with the
/// columns ADO.NET gives them: MetaDataCollections, Restrictions, whose name is the column each one filters, and ReservedWords.
/// </summary>
internal static class MetaDataSchemaTables
{
    public static DataTable MetaDataCollections()
    {
        DataTable table = Table(DbMetaDataCollectionNames.MetaDataCollections, (DbMetaDataColumnNames.CollectionName, typeof(string)),
            (DbMetaDataColumnNames.NumberOfRestrictions, typeof(int)), (DbMetaDataColumnNames.NumberOfIdentifierParts, typeof(int)));
        foreach(SchemaCollection collection in SchemaCollections.All)
            table.Rows.Add(collection.Name, collection.Restrictions.Count, collection.IdentifierParts);
        return table;
    }

    public static DataTable Restrictions()
    {
        DataTable table = Table(DbMetaDataCollectionNames.Restrictions, ("CollectionName", typeof(string)), ("RestrictionName", typeof(string)),
            ("RestrictionDefault", typeof(string)), ("RestrictionNumber", typeof(int)));
        foreach(SchemaCollection collection in SchemaCollections.All)
        {
            for(int position = 0; position < collection.Restrictions.Count; position++)
                table.Rows.Add(collection.Name, collection.Restrictions[position], DBNull.Value, position + 1);
        }
        return table;
    }

    public static DataTable ReservedWords()
    {
        DataTable table = Table(DbMetaDataCollectionNames.ReservedWords, (DbMetaDataColumnNames.ReservedWord, typeof(string)));
        foreach(string word in ProviderReservedWords.All)
            table.Rows.Add(word);
        return table;
    }

    public static DataTable Table(string name, params (string Name, Type Type)[] columns)
    {
        DataTable table = new DataTable(name) { Locale = CultureInfo.InvariantCulture };
        foreach((string Name, Type Type) column in columns)
            table.Columns.Add(column.Name, column.Type);
        return table;
    }
}
