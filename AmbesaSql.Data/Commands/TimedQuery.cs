using System.Text.Json;
using AmbesaSql.Data.Sessions;

namespace AmbesaSql.Data.Commands;

/// <summary>
/// QueryAsync of a command: the QueryAsync of the session of its connection, the same as
/// ISqlExecutor.QueryAsync, cancelled by Cancel of the command, by the token of the call or past the CommandTimeout, which gives 57014 with
/// a message that names CommandTimeout.
/// </summary>
internal sealed class TimedQuery(int timeoutSeconds)
{
    private readonly CancellationTokenSource Cancelled = new CancellationTokenSource();
    private bool TimedOut;

    public void Cancel() => Cancelled.Cancel();

    public async Task<IReadOnlyList<T>> RunAsync<T>(IProviderSession session, string sql, Dictionary<string, object?>? parameters, JsonSerializerOptions? options,
        CancellationToken cancellationToken)
    {
        using CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, Cancelled.Token);
        using CancellationTokenSource deadline = timeoutSeconds == 0 ? new CancellationTokenSource() : new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        using CancellationTokenRegistration onDeadline = deadline.Token.Register(() =>
        {
            TimedOut = true;
            stopping.Cancel();
        });
        IReadOnlyList<T> rows;
        try
        {
            rows = await session.QueryAsync<T>(sql, parameters, options, stopping.Token);
        }
        catch(QueryCanceledException) when (TimedOut)
        {
            throw ScriptRun.PastCommandTimeout(timeoutSeconds);
        }
        return rows;
    }
}
