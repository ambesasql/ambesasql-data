using System.Globalization;

namespace AmbesaSql.Data.Schema;

/// <summary>
/// The collections of GetSchema that describe the server and its types: DataSourceInformation, with
/// @name parameters, identifiers between backticks that do not distinguish case and ; between statements, and DataTypes, the types of a
/// column of a table with their .NET type and their DbType as ProviderDbType.
/// </summary>
internal static class DataSourceSchemaTables
{
    private const string IDENTIFIER_PATTERN = @"^[\p{L}_][\p{L}0-9_]{0,127}$";

    public static DataTable DataSourceInformation(string serverVersion)
    {
        DataTable table = MetaDataSchemaTables.Table(DbMetaDataCollectionNames.DataSourceInformation,
            (DbMetaDataColumnNames.CompositeIdentifierSeparatorPattern, typeof(string)), (DbMetaDataColumnNames.DataSourceProductName, typeof(string)),
            (DbMetaDataColumnNames.DataSourceProductVersion, typeof(string)), (DbMetaDataColumnNames.DataSourceProductVersionNormalized, typeof(string)),
            (DbMetaDataColumnNames.GroupByBehavior, typeof(GroupByBehavior)), (DbMetaDataColumnNames.IdentifierPattern, typeof(string)),
            (DbMetaDataColumnNames.IdentifierCase, typeof(IdentifierCase)), (DbMetaDataColumnNames.OrderByColumnsInSelect, typeof(bool)),
            (DbMetaDataColumnNames.ParameterMarkerFormat, typeof(string)), (DbMetaDataColumnNames.ParameterMarkerPattern, typeof(string)),
            (DbMetaDataColumnNames.ParameterNamePattern, typeof(string)), (DbMetaDataColumnNames.QuotedIdentifierPattern, typeof(string)),
            (DbMetaDataColumnNames.QuotedIdentifierCase, typeof(IdentifierCase)), (DbMetaDataColumnNames.StatementSeparatorPattern, typeof(string)),
            (DbMetaDataColumnNames.StringLiteralPattern, typeof(string)), (DbMetaDataColumnNames.SupportedJoinOperators, typeof(SupportedJoinOperators)));
        table.Rows.Add(@"\.", "AmbesaSQL", serverVersion, Normalized(serverVersion), GroupByBehavior.Unrelated, IDENTIFIER_PATTERN, IdentifierCase.Insensitive,
            false, "@{0}", @"@([\p{L}_][\p{L}0-9_]*)", IDENTIFIER_PATTERN, "`([^`]*)`", IdentifierCase.Insensitive, ";", "'(([^']|'')*)'",
            SupportedJoinOperators.Inner | SupportedJoinOperators.LeftOuter | SupportedJoinOperators.RightOuter | SupportedJoinOperators.FullOuter);
        return table;
    }

    public static DataTable DataTypes()
    {
        DataTable table = MetaDataSchemaTables.Table(DbMetaDataCollectionNames.DataTypes, (DbMetaDataColumnNames.TypeName, typeof(string)),
            (DbMetaDataColumnNames.ProviderDbType, typeof(int)), (DbMetaDataColumnNames.DataType, typeof(string)), (DbMetaDataColumnNames.CreateFormat, typeof(string)),
            (DbMetaDataColumnNames.CreateParameters, typeof(string)), (DbMetaDataColumnNames.IsAutoIncrementable, typeof(bool)), (DbMetaDataColumnNames.IsBestMatch, typeof(bool)),
            (DbMetaDataColumnNames.IsFixedLength, typeof(bool)), (DbMetaDataColumnNames.IsLong, typeof(bool)), (DbMetaDataColumnNames.IsNullable, typeof(bool)),
            (DbMetaDataColumnNames.IsSearchable, typeof(bool)), (DbMetaDataColumnNames.IsSearchableWithLike, typeof(bool)));
        AddType(table, "TEXT", DbType.String, typeof(string), isBestMatch: true, isLong: true, isSearchable: true, isSearchableWithLike: true);
        table.Rows.Add("CHARACTER", (int)DbType.StringFixedLength, typeof(string).FullName, "CHAR({0})", "length", false, false, true, false, true, true, true);
        table.Rows.Add("NUMBER", (int)DbType.Decimal, typeof(decimal).FullName, "NUMBER:{0}", "scale", true, true, false, false, true, true, false);
        AddType(table, "BOOLEAN", DbType.Boolean, typeof(bool), isBestMatch: true, isLong: false, isSearchable: true, isSearchableWithLike: false);
        AddType(table, "DATE", DbType.Date, typeof(DateTime), isBestMatch: true, isLong: false, isSearchable: true, isSearchableWithLike: false);
        AddType(table, "TIME", DbType.Time, typeof(TimeSpan), isBestMatch: true, isLong: false, isSearchable: true, isSearchableWithLike: false);
        AddType(table, "TIMESTAMP", DbType.DateTimeOffset, typeof(DateTimeOffset), isBestMatch: true, isLong: false, isSearchable: true, isSearchableWithLike: false);
        AddType(table, "GUID", DbType.Guid, typeof(Guid), isBestMatch: true, isLong: false, isSearchable: true, isSearchableWithLike: false);
        AddType(table, "BLOB", DbType.Binary, typeof(byte[]), isBestMatch: true, isLong: true, isSearchable: false, isSearchableWithLike: false);
        AddType(table, "JSON", DbType.String, typeof(string), isBestMatch: false, isLong: true, isSearchable: false, isSearchableWithLike: false);
        table.Rows.Add("VECTOR", (int)DbType.Object, typeof(float[]).FullName, "VECTOR:{0}", "dimensions", false, true, false, false, true, false, false);
        table.Rows.Add("GEOGRAPHY", (int)DbType.Object, typeof(AmbesaSqlGeography).FullName, "GEOGRAPHY", DBNull.Value, false, true, false, false, true, false, false);
        AddType(table, "PASSWORD", DbType.String, typeof(string), isBestMatch: false, isLong: false, isSearchable: false, isSearchableWithLike: false);
        return table;
    }

    private static void AddType(DataTable table, string name, DbType dbType, Type clrType, bool isBestMatch, bool isLong, bool isSearchable, bool isSearchableWithLike) =>
        table.Rows.Add(name, (int)dbType, clrType.FullName, name, DBNull.Value, false, isBestMatch, false, isLong, true, isSearchable, isSearchableWithLike);

    /// <summary>The version as ADO.NET normalizes it, nn.nn.nnnn, or the version as it is when it is not one.</summary>
    private static string Normalized(string serverVersion) =>
        Version.TryParse(serverVersion, out Version? version)
            ? string.Create(CultureInfo.InvariantCulture, $"{version.Major:00}.{version.Minor:00}.{Math.Max(version.Build, 0):0000}")
            : serverVersion;
}
