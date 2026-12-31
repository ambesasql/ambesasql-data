using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using AmbesaSql.Data.Commands;
using AmbesaSql.Data.Connections;
using AmbesaSql.Data.Parameters;
using AmbesaSql.Data.Reading;

namespace AmbesaSql.Data;

/// <summary>
/// A script with its parameters, as ExecuteAsync, on the session of its connection. Only
/// CommandType.Text. ExecuteNonQuery and ExecuteScalar read the whole script and throw the error of its first statement that failed;
/// ExecuteReader gives the reader on its first result with rows. CommandTimeout, 30 s by default, and Cancel send CANCEL.
/// </summary>
public sealed class AmbesaSqlCommand : DbCommand
{
    private const int DEFAULT_COMMAND_TIMEOUT_SECONDS = 30;

    private string Text = string.Empty;
    private int TimeoutSeconds = DEFAULT_COMMAND_TIMEOUT_SECONDS;
    private bool? OwnSingleStatement;
    private AmbesaSqlConnection? OwnConnection;
    private ScriptRun? Running;
    private TimedQuery? Querying;

    public AmbesaSqlCommand()
    {
    }

    public AmbesaSqlCommand(string commandText, AmbesaSqlConnection? connection = null)
    {
        CommandText = commandText;
        OwnConnection = connection;
    }

    [AllowNull]
    public override string CommandText { get => Text; set => Text = value ?? string.Empty; }

    /// <summary>The seconds each wait for the server may last, 0 without a limit; past them the provider sends CANCEL (57014).</summary>
    public override int CommandTimeout
    {
        get => TimeoutSeconds;
        set => TimeoutSeconds = value >= 0 ? value : throw new InvalidArgumentValueException(nameof(CommandTimeout), "is a number of seconds, or 0 without a limit, never negative.");
    }

    /// <summary>
    /// Whether the command admits one statement: a text with more is SqlSyntaxException, and nothing of it runs. What its connection says until it
    /// is given, so false runs a script on a connection of Single Statement, and true admits one on any connection. No statement of the text changes it.
    /// </summary>
    public bool SingleStatement { get => OwnSingleStatement ?? OwnConnection?.SingleStatement ?? false; set => OwnSingleStatement = value; }

    public override CommandType CommandType { get; set; } = CommandType.Text;

    public override bool DesignTimeVisible { get; set; }

    public override UpdateRowSource UpdatedRowSource { get; set; }

    public new AmbesaSqlConnection? Connection { get => OwnConnection; set => OwnConnection = value; }

    public new AmbesaSqlParameterCollection Parameters { get; } = new AmbesaSqlParameterCollection();

    protected override DbConnection? DbConnection
    {
        get => OwnConnection;
        set => OwnConnection = value is null or AmbesaSqlConnection ? (AmbesaSqlConnection?)value
            : throw new DatatypeMismatchException($"The connection of an AmbesaSqlCommand is an AmbesaSqlConnection, and this one is {value.GetType().Name}.");
    }

    protected override DbParameterCollection DbParameterCollection => Parameters;

    /// <summary>Not checked: the transaction is the one of the session of the connection, as in Npgsql.</summary>
    protected override DbTransaction? DbTransaction { get; set; }

    /// <summary>CANCEL for the script or the query in course, or nothing without one, as in ADO.NET.</summary>
    public override void Cancel()
    {
        Running?.Cancel();
        Querying?.Cancel();
    }

    /// <summary>
    /// Writes into <paramref name="destination"/>, block by block, the rows of the statement that gives rows as the engine writes them; a
    /// second statement with rows, or none, is SqlSyntaxException. The stream is not closed.
    /// </summary>
    public Task ExecuteJsonAsync(Stream destination, CancellationToken cancellationToken = default) =>
        TokenCancellation.RunAsync(() => WriteJsonAsync(destination, cancellationToken), cancellationToken);

    private async Task WriteJsonAsync(Stream destination, CancellationToken cancellationToken)
    {
        ScriptResults results = await StartAsync();
        try
        {
            await JsonResultWriter.WriteAsync(results, destination, cancellationToken);
        }
        catch(OperationCanceledException)
        {
            results.Cancel();
            throw;
        }
        finally
        {
            await results.EndAsync();
        }
    }

    /// <summary>The same as ISqlExecutor.QueryAsync with the text and the parameters of the command, within its CommandTimeout.</summary>
    public Task<IReadOnlyList<T>> QueryAsync<T>(JsonSerializerOptions? options = null, CancellationToken cancellationToken = default)
    {
        Sessions.IProviderSession session = (OwnConnection ?? throw ConnectionStates.Closed("running a command, and give the command its connection"))
            .OpenSession("running a command");
        Querying = new TimedQuery(TimeoutSeconds);
        return TokenCancellation.RunAsync(() => Querying.RunAsync<T>(session, Text, ParameterValues.Of(Parameters), options, cancellationToken), cancellationToken);
    }

    /// <summary>Nothing: the engine prepares each statement when it runs it.</summary>
    public override void Prepare()
    {
    }

    public new AmbesaSqlParameter CreateParameter() => new AmbesaSqlParameter();

    public override int ExecuteNonQuery() => Synchronously.Wait(ExecuteNonQueryAsync(CancellationToken.None));

    public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken) => TokenCancellation.RunAsync(() => RunToTheEndAsync(cancellationToken), cancellationToken);

    private async Task<int> RunToTheEndAsync(CancellationToken cancellationToken)
    {
        ScriptResults results = await StartAsync();
        try
        {
            await results.SkipToTheEndAsync(cancellationToken);
        }
        finally
        {
            await results.EndAsync();
        }
        return results.RecordsAffected;
    }

    public override object? ExecuteScalar() => Synchronously.Wait(ExecuteScalarAsync(CancellationToken.None));

    public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken) => TokenCancellation.RunAsync(() => FirstValueAsync(cancellationToken), cancellationToken);

    private async Task<object?> FirstValueAsync(CancellationToken cancellationToken)
    {
        ScriptResults results = await StartAsync();
        object? value;
        try
        {
            string? first = await results.NextResultAsync(cancellationToken);
            value = first is null ? null : FirstValueOf(first);
            await results.SkipToTheEndAsync(cancellationToken);
        }
        finally
        {
            await results.EndAsync();
        }
        return value;
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => Synchronously.Wait(ExecuteDbDataReaderAsync(behavior, CancellationToken.None));

    protected override Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken) =>
        TokenCancellation.RunAsync(() => OpenReaderAsync(behavior, cancellationToken), cancellationToken);

    private async Task<DbDataReader> OpenReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken)
    {
        ScriptResults results = await StartAsync();
        string? first;
        try
        {
            first = await results.NextResultAsync(cancellationToken);
        }
        catch(AmbesaSqlException)
        {
            await results.EndAsync();
            throw;
        }
        return new AmbesaSqlDataReader(new ReaderCursor(results, first), behavior.HasFlag(CommandBehavior.CloseConnection) ? OwnConnection : null);
    }

    protected override DbParameter CreateDbParameter() => CreateParameter();

    private async Task<ScriptResults> StartAsync()
    {
        if(CommandType != CommandType.Text)
            throw new FeatureNotSupportedException($"CommandType.{CommandType} is not supported: AmbesaSQL runs CommandType.Text, and a procedure is called with CALL in the text.");
        AmbesaSqlConnection connection = OwnConnection ?? throw ConnectionStates.Closed("running a command, and give the command its connection");
        Sessions.IProviderSession session = connection.OpenSession("running a command");
        Dictionary<string, object?>? parameters = ParameterValues.Of(Parameters);
        Running = await ScriptRun.StartAsync(session, Text, parameters, SingleStatement, TimeoutSeconds);
        return new ScriptResults(Running, connection);
    }

    private static object? FirstValueOf(string firstBlock)
    {
        using RowBlock block = RowBlock.Of(firstBlock);
        System.Text.Json.JsonElement? first = block.First?.EnumerateObject().Select(property => (System.Text.Json.JsonElement?)property.Value).FirstOrDefault();
        return block.Count == 0 ? null : ColumnValues.ValueOf(first);
    }
}
