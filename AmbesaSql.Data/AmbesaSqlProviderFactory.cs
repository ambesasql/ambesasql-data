namespace AmbesaSql.Data;

/// <summary>
/// The factory of the provider for DbProviderFactories and the tools that only take a DbProviderFactory:
/// DbProviderFactories.RegisterFactory("AmbesaSql.Data", AmbesaSqlProviderFactory.Instance). It creates the connection, the command,
/// the parameter and the builder of the connection string; there is no data adapter nor command builder.
/// </summary>
public sealed class AmbesaSqlProviderFactory : DbProviderFactory
{
    public static readonly AmbesaSqlProviderFactory Instance = new AmbesaSqlProviderFactory();

    private AmbesaSqlProviderFactory()
    {
    }

    public override DbConnection CreateConnection() => new AmbesaSqlConnection();

    public override DbCommand CreateCommand() => new AmbesaSqlCommand();

    public override DbParameter CreateParameter() => new AmbesaSqlParameter();

    public override DbConnectionStringBuilder CreateConnectionStringBuilder() => new AmbesaSqlConnectionStringBuilder();
}
