namespace AmbesaSql.Data.Schema;

/// <summary>
/// The collections of GetSchema: the common ones of ADO.NET, without restrictions, and the ones of
/// the catalog, filtered by columns of their view. A name is found without distinguishing case; one of no collection, or more restrictions
/// than a collection has, is <see cref="InvalidArgumentValueException"/> (22023).
/// </summary>
internal static class SchemaCollections
{
    public static readonly IReadOnlyList<SchemaCollection> All =
    [
        new SchemaCollection(DbMetaDataCollectionNames.MetaDataCollections, null, [], 0),
        new SchemaCollection(DbMetaDataCollectionNames.Restrictions, null, [], 0),
        new SchemaCollection(DbMetaDataCollectionNames.DataSourceInformation, null, [], 0),
        new SchemaCollection(DbMetaDataCollectionNames.DataTypes, null, [], 0),
        new SchemaCollection(DbMetaDataCollectionNames.ReservedWords, null, [], 0),
        new SchemaCollection("Tables", "TABLES", ["TABLE_CATALOG", "TABLE_SCHEMA", "TABLE_NAME", "TABLE_TYPE"], 3),
        new SchemaCollection("Columns", "COLUMNS", ["TABLE_CATALOG", "TABLE_SCHEMA", "TABLE_NAME", "COLUMN_NAME"], 4),
        new SchemaCollection("Indexes", "INDEXES", ["TABLE_CATALOG", "TABLE_SCHEMA", "TABLE_NAME", "INDEX_NAME"], 4),
        new SchemaCollection("Views", "VIEWS", ["TABLE_CATALOG", "TABLE_SCHEMA", "TABLE_NAME"], 3),
        new SchemaCollection("Routines", "ROUTINES", ["ROUTINE_CATALOG", "ROUTINE_SCHEMA", "ROUTINE_NAME", "ROUTINE_TYPE"], 3)
    ];

    public static SchemaCollection Named(string? collectionName) =>
        All.FirstOrDefault(collection => collection.Name.Equals(collectionName, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidArgumentValueException("GetSchema",
                $"the collection {collectionName} does not exist; the collections are {string.Join(", ", All.Select(collection => collection.Name))}.");

    public static string?[] Checked(SchemaCollection collection, string?[]? restrictionValues)
    {
        string?[] restrictions = restrictionValues ?? [];
        if(restrictions.Length > collection.Restrictions.Count)
        {
            string allowed = collection.Restrictions.Count == 0 ? "none" : string.Join(", ", collection.Restrictions);
            throw new InvalidArgumentValueException("GetSchema",
                $"the collection {collection.Name} takes {collection.Restrictions.Count} restrictions ({allowed}), and {restrictions.Length} were given.");
        }
        return restrictions;
    }
}
