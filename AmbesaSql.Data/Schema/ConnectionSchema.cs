namespace AmbesaSql.Data.Schema;

/// <summary>
/// GetSchema of an open connection: the collection by its name, its restrictions checked, and its
/// table, from its view of INFORMATION_SCHEMA or built by the provider for the common ones of ADO.NET. Closed, 08003.
/// </summary>
internal static class ConnectionSchema
{
    public static async Task<DataTable> ReadAsync(AmbesaSqlConnection connection, string collectionName, string?[]? restrictionValues, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string serverVersion = connection.OpenSession("reading its schema").ServerVersion;
        SchemaCollection collection = SchemaCollections.Named(collectionName);
        string?[] restrictions = SchemaCollections.Checked(collection, restrictionValues);
        DataTable table = collection.Name switch
        {
            _ when collection.View is not null => await CatalogSchemaQuery.RunAsync(connection, collection, restrictions, cancellationToken),
            nameof(DbMetaDataCollectionNames.MetaDataCollections) => MetaDataSchemaTables.MetaDataCollections(),
            nameof(DbMetaDataCollectionNames.Restrictions) => MetaDataSchemaTables.Restrictions(),
            nameof(DbMetaDataCollectionNames.DataSourceInformation) => DataSourceSchemaTables.DataSourceInformation(serverVersion),
            nameof(DbMetaDataCollectionNames.DataTypes) => DataSourceSchemaTables.DataTypes(),
            _ => MetaDataSchemaTables.ReservedWords()
        };
        return table;
    }
}
