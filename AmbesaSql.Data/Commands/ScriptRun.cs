using AmbesaSql.Data.Sessions;

namespace AmbesaSql.Data.Commands;

/// <summary>
/// The script of a command in course on the session of its connection. Each wait for a
/// part of the answer has the CommandTimeout of the command, and the token of the call that waits: past it, or cancelled, it cancels the
/// script, and the statement gives 57014, with a message that names CommandTimeout when that was the reason. The time the program spends
/// on the rows does not count.
/// </summary>
internal sealed class ScriptRun
{
    private const string QUERY_CANCELED = "57014";

    private readonly IProviderScript Script;
    private readonly int TimeoutSeconds;
    private bool TimedOut;

    private ScriptRun(IProviderScript script, int timeoutSeconds)
    {
        Script = script;
        TimeoutSeconds = timeoutSeconds;
    }

    public static async Task<ScriptRun> StartAsync(IProviderSession session, string sql, Dictionary<string, object?>? parameters, bool singleStatement, int timeoutSeconds) =>
        new ScriptRun(await session.StartScriptAsync(sql, parameters, singleStatement), timeoutSeconds);

    public void Cancel() => Script.Cancel();

    /// <summary>The next part of the script, or null after its end.</summary>
    public async Task<ProviderScriptPart?> NextPartAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource deadline = TimeoutSeconds == 0 ? new CancellationTokenSource() : new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        using CancellationTokenRegistration onDeadline = deadline.Token.Register(() =>
        {
            TimedOut = true;
            Script.Cancel();
        });
        using CancellationTokenRegistration onToken = cancellationToken.Register(Script.Cancel);
        return await Script.NextPartAsync();
    }

    /// <summary>The rest of the script, read and dropped, so that the connection is ready for the next command.</summary>
    public Task EndAsync() => Script.EndAsync();

    /// <summary>The exception of the error of a statement, as locally, or the one that names CommandTimeout when the provider cancelled it for that.</summary>
    public AmbesaSqlException ExceptionOf(SqlStatementError error) =>
        TimedOut && error.SqlState == QUERY_CANCELED ? PastCommandTimeout(TimeoutSeconds) : error.ToException();

    /// <summary>The cancellation of a command that did not end within its CommandTimeout, with a message that names it.</summary>
    public static QueryCanceledException PastCommandTimeout(int timeoutSeconds) =>
        new QueryCanceledException($"The command did not end within its CommandTimeout ({timeoutSeconds} s), so it was cancelled.");
}
