using AmbesaSql.Data.Connections;

namespace AmbesaSql.Data;

/// <summary>
/// The connections of one connection string, the base class of ADO.NET that the
/// dependency injection, Dapper and EF Core use. Create reads the string at once, with the errors of the connection. Remotely its connections
/// share the pool of the string, as any connection with it; locally they are of the engine of the process, or of the engine of the DI when
/// AddAmbesaSqlDataSource registered it. Disposing it closes nothing: the client of each string and the engines live beyond it.
/// </summary>
public sealed class AmbesaSqlDataSource : DbDataSource
{
    private readonly string Text;
    private readonly IServiceProvider? EngineServices;

    private AmbesaSqlDataSource(string connectionString, IServiceProvider? engineServices)
    {
        Text = connectionString;
        EngineServices = engineServices;
    }

    public override string ConnectionString => Text;

    public static AmbesaSqlDataSource Create(string connectionString)
    {
        ConnectionStrings.Read(connectionString);
        return new AmbesaSqlDataSource(connectionString, null);
    }

    /// <summary>
    /// A data source on the engine of the application, also several with different strings on one engine (what AddAmbesaSqlDataSource
    /// registers): without Host, its connections are of the engine that the application registered with
    /// AddAmbesaSql in <paramref name="engineServices"/>, and without that engine it is InvalidConnectionStringException (22023).
    /// </summary>
    public static AmbesaSqlDataSource Create(string connectionString, IServiceProvider engineServices)
    {
        ConnectionSettings settings = ConnectionStrings.Read(connectionString);
        if(settings.Local is not null)
            Sessions.LocalSessions.Installed!.ThrowUnlessTheEngineIsRegistered(engineServices);
        return new AmbesaSqlDataSource(connectionString, settings.Local is null ? null : engineServices);
    }

    public new AmbesaSqlConnection CreateConnection() => new AmbesaSqlConnection(Text, EngineServices);

    public new AmbesaSqlConnection OpenConnection() => Synchronously.Wait(OpenConnectionAsync().AsTask());

    public new async ValueTask<AmbesaSqlConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        AmbesaSqlConnection connection = CreateConnection();
        try
        {
            await connection.OpenAsync(cancellationToken);
        }
        catch(AmbesaSqlException)
        {
            await connection.DisposeAsync();
            throw;
        }
        return connection;
    }

    protected override DbConnection CreateDbConnection() => CreateConnection();

    protected override DbConnection OpenDbConnection() => OpenConnection();

    protected override async ValueTask<DbConnection> OpenDbConnectionAsync(CancellationToken cancellationToken = default) => await OpenConnectionAsync(cancellationToken);
}
