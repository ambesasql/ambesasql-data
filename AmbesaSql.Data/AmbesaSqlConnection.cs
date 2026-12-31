using System.Diagnostics.CodeAnalysis;
using AmbesaSql.Data.Connections;
using AmbesaSql.Data.Integrations;
using AmbesaSql.Data.Schema;
using AmbesaSql.Data.Sessions;
using AmbesaSql.Entities.Interfaces.Blobs;

namespace AmbesaSql.Data;

/// <summary>
/// A session of AmbesaSQL: remotely, a session of the AmbesaSqlClient of its
/// connection string, one client per string; locally, without Host, a session of the engine of the DI when it comes from
/// AddAmbesaSqlDataSource, or of the engine of the process. Open takes it and Close gives it back, which rolls back an open transaction.
/// The string is read when it is given; ChangeDatabase is USE.
/// </summary>
public sealed class AmbesaSqlConnection : DbConnection, IBlobStreams
{
    private readonly IServiceProvider? EngineServices;
    private string Text = string.Empty;
    private ConnectionSettings? Settings;
    private IProviderSession? Session;
    private string? CurrentDatabase;
    private bool? OwnSingleStatement;

    public AmbesaSqlConnection()
    {
        DapperPackage.AddTypeHandlersOnce();
    }

    public AmbesaSqlConnection(string connectionString)
        : this()
    {
        ConnectionString = connectionString;
    }

    /// <summary>A connection of the engine of the DI, from AddAmbesaSqlDataSource, when the string has no Host.</summary>
    internal AmbesaSqlConnection(string connectionString, IServiceProvider? engineServices)
        : this(connectionString)
    {
        EngineServices = engineServices;
    }

    [AllowNull]
    public override string ConnectionString
    {
        get => Text;
        set
        {
            if(Session is not null)
                throw ConnectionStates.AlreadyOpen("change its ConnectionString");
            string text = value ?? string.Empty;
            Settings = text.Length == 0 ? null : ConnectionStrings.Read(text);
            Text = text;
        }
    }

    /// <summary>Each warning (class 01) of the statements of its commands, when its statement ends; no data (02000) is RecordsAffected 0.</summary>
    public event EventHandler<AmbesaSqlInfoMessageEventArgs>? InfoMessage;

    public override string Database => CurrentDatabase ?? Settings?.Remote?.Database ?? Settings?.Local?.Database ?? string.Empty;

    /// <summary>
    /// Whether its commands admit one statement: what Single Statement of the connection string says until it is given here, and each command may say
    /// otherwise. For the libraries that make the commands themselves, as Dapper; it may change while the connection is open.
    /// </summary>
    public bool SingleStatement
    {
        get => OwnSingleStatement ?? Settings?.Remote?.SingleStatement ?? Settings?.Local?.SingleStatement ?? false;
        set => OwnSingleStatement = value;
    }

    public override string DataSource => Settings?.Remote?.Host ?? string.Empty;

    public override string ServerVersion => OpenSession("read its ServerVersion").ServerVersion;

    public override ConnectionState State => Session is null ? ConnectionState.Closed : ConnectionState.Open;

    protected override DbProviderFactory DbProviderFactory => AmbesaSqlProviderFactory.Instance;

    public override void Open() => Synchronously.Wait(OpenAsync(CancellationToken.None));

    public override async Task OpenAsync(CancellationToken cancellationToken)
    {
        if(Session is not null)
            throw ConnectionStates.AlreadyOpen("open it again");
        cancellationToken.ThrowIfCancellationRequested();
        Task<IProviderSession> opening = ConnectionSessions.OpenAsync(Text, Settings ?? ConnectionStrings.Read(Text), EngineServices);
        try
        {
            Session = await opening.WaitAsync(cancellationToken);
        }
        catch(OperationCanceledException)
        {
            _ = ConnectionSessions.GiveBackAsync(opening);
            throw;
        }
        CurrentDatabase = null;
        OnStateChange(new StateChangeEventArgs(ConnectionState.Closed, ConnectionState.Open));
    }

    public override void Close() => Synchronously.Wait(CloseAsync());

    public override async Task CloseAsync()
    {
        IProviderSession? session = Session;
        if(session is not null)
        {
            Session = null;
            CurrentDatabase = null;
            await session.DisposeAsync();
            OnStateChange(new StateChangeEventArgs(ConnectionState.Open, ConnectionState.Closed));
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await CloseAsync();
        GC.SuppressFinalize(this);
    }

    public override void ChangeDatabase(string databaseName) => Synchronously.Wait(ChangeDatabaseAsync(databaseName));

    public override async Task ChangeDatabaseAsync(string databaseName, CancellationToken cancellationToken = default)
    {
        IProviderSession session = OpenSession("change its database");
        string name = DatabaseNames.Checked(databaseName);
        await TokenCancellation.RunAsync(() => session.ExecuteNonQueryAsync("USE " + name, cancellationToken), cancellationToken);
        CurrentDatabase = name;
    }

    public override DataTable GetSchema() => GetSchema(DbMetaDataCollectionNames.MetaDataCollections);

    public override DataTable GetSchema(string collectionName) => GetSchema(collectionName, []);

    public override DataTable GetSchema(string collectionName, string?[] restrictionValues) => Synchronously.Wait(GetSchemaAsync(collectionName, restrictionValues));

    public override Task<DataTable> GetSchemaAsync(CancellationToken cancellationToken = default) =>
        GetSchemaAsync(DbMetaDataCollectionNames.MetaDataCollections, [], cancellationToken);

    public override Task<DataTable> GetSchemaAsync(string collectionName, CancellationToken cancellationToken = default) => GetSchemaAsync(collectionName, [], cancellationToken);

    /// <summary>The collection from its view of INFORMATION_SCHEMA, or one of the common ones of ADO.NET.</summary>
    public override Task<DataTable> GetSchemaAsync(string collectionName, string?[] restrictionValues, CancellationToken cancellationToken = default) =>
        ConnectionSchema.ReadAsync(this, collectionName, restrictionValues, cancellationToken);

    /// <summary>The BLOB value by the key of its row, by parts, never held in memory.</summary>
    public Task<bool> CopyBlobToAsync(string tableName, object primaryKey, string columnName, Stream destination, CancellationToken cancellationToken = default) =>
        TokenCancellation.RunAsync(() => OpenSession("copying a BLOB").CopyBlobToAsync(tableName, primaryKey, columnName, destination, cancellationToken), cancellationToken);

    public Task WriteBlobAsync(string tableName, object primaryKey, string columnName, Stream content, CancellationToken cancellationToken = default) =>
        TokenCancellation.RunAsync(() => OpenSession("writing a BLOB").WriteBlobAsync(tableName, primaryKey, columnName, content, cancellationToken), cancellationToken);

    /// <summary>The session of the open connection, for its commands and transactions; closed, 08003 naming <paramref name="action"/>.</summary>
    internal IProviderSession OpenSession(string action) => Session ?? throw ConnectionStates.Closed(action);

    internal void OnInfoMessage(SqlStatementCondition condition) => InfoMessage?.Invoke(this, new AmbesaSqlInfoMessageEventArgs(condition.SqlState, condition.Message));

    public new AmbesaSqlTransaction BeginTransaction() => BeginTransaction(IsolationLevel.Unspecified);

    public new AmbesaSqlTransaction BeginTransaction(IsolationLevel isolationLevel) => (AmbesaSqlTransaction)BeginDbTransaction(isolationLevel);

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        Synchronously.Wait(BeginDbTransactionAsync(isolationLevel, CancellationToken.None).AsTask());

    /// <summary>
    /// BEGIN, or with one of the four levels of the standard START TRANSACTION ISOLATION LEVEL, so that the engine decides, and runs it serializable
    /// itself; Snapshot and Chaos are not of the standard and are 0A000.
    /// </summary>
    protected override async ValueTask<DbTransaction> BeginDbTransactionAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken)
    {
        IProviderSession session = OpenSession("beginning a transaction");
        string beginStatement = isolationLevel switch
        {
            IsolationLevel.Unspecified => "BEGIN",
            IsolationLevel.ReadUncommitted => "START TRANSACTION ISOLATION LEVEL READ UNCOMMITTED",
            IsolationLevel.ReadCommitted => "START TRANSACTION ISOLATION LEVEL READ COMMITTED",
            IsolationLevel.RepeatableRead => "START TRANSACTION ISOLATION LEVEL REPEATABLE READ",
            IsolationLevel.Serializable => "START TRANSACTION ISOLATION LEVEL SERIALIZABLE",
            _ => throw new FeatureNotSupportedException($"IsolationLevel.{isolationLevel} is not supported: it is not a level of the standard. "
                + "Begin it with ReadUncommitted, ReadCommitted, RepeatableRead, Serializable or Unspecified; the transactions of AmbesaSQL always run serializable.")
        };
        await TokenCancellation.RunAsync(() => session.ExecuteNonQueryAsync(beginStatement, cancellationToken), cancellationToken);
        return new AmbesaSqlTransaction(this);
    }

    public new AmbesaSqlCommand CreateCommand() => new AmbesaSqlCommand(string.Empty, this);

    protected override DbCommand CreateDbCommand() => CreateCommand();

    protected override void Dispose(bool disposing)
    {
        if(disposing)
            Close();
        base.Dispose(disposing);
    }
}
