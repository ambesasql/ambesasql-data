using AmbesaSql.Data.Sessions;

namespace AmbesaSql.Data.Commands;

/// <summary>
/// The results of a script for ADO.NET: only the statements that give rows are a result;
/// the others add their rows to <see cref="RecordsAffected"/> when they are an INSERT, UPDATE, DELETE or MERGE. The error of a statement
/// is thrown when it is reached, and by <see cref="SkipToTheEndAsync"/> once the script ended, the first one; the statements after it already ran.
/// Each warning (class 01) of a statement goes to InfoMessage of the connection when the statement ends.
/// </summary>
internal sealed class ScriptResults(ScriptRun run, AmbesaSqlConnection connection)
{
    private static readonly HashSet<SqlStatementKind> Writes = [SqlStatementKind.Insert, SqlStatementKind.Update, SqlStatementKind.Delete, SqlStatementKind.Merge];

    public int RecordsAffected { get; private set; } = -1;

    /// <summary>The naming policy of the keys of the rows of the current result, which its STATEMENT gave.</summary>
    public string? OutputNames { get; private set; }

    /// <summary>The columns of the current result, which its STATEMENT gave.</summary>
    public IReadOnlyList<AmbesaSql.Protocol.Bodies.StatementColumn>? Columns { get; private set; }

    /// <summary>Whether the rows of the current result ended, also by its error, or there is no current result.</summary>
    public bool ResultEnded { get; private set; } = true;

    /// <summary>The first block of the next statement that gives rows, or null when the script ended; the error of a statement on the way is thrown.</summary>
    public async Task<string?> NextResultAsync(CancellationToken cancellationToken)
    {
        string? firstBlock = null;
        bool ended = false;
        while(firstBlock is null && !ended)
        {
            ProviderScriptPart? part = await run.NextPartAsync(cancellationToken);
            ended = part is null;
            if(part?.Kind == ProviderScriptPartKind.StatementStarted)
            {
                OutputNames = part.OutputNames;
                Columns = part.Columns;
            }
            else if(part?.Kind == ProviderScriptPartKind.Rows)
                firstBlock = part.Rows;
            else if(part?.Kind == ProviderScriptPartKind.StatementEnded && Counted(part.Ended!) is AmbesaSqlException failed)
                throw failed;
        }
        ResultEnded = firstBlock is null;
        return firstBlock;
    }

    /// <summary>The next block of the current result, or null when it ended; its error, also in the middle of its rows, is thrown.</summary>
    public async Task<string?> NextBlockAsync(CancellationToken cancellationToken)
    {
        string? block = null;
        while(block is null && !ResultEnded)
        {
            ProviderScriptPart? part = await run.NextPartAsync(cancellationToken);
            ResultEnded = part is null or { Kind: ProviderScriptPartKind.StatementEnded };
            if(part?.Kind == ProviderScriptPartKind.Rows)
                block = part.Rows;
            else if(part?.Kind == ProviderScriptPartKind.StatementEnded && Counted(part.Ended!) is AmbesaSqlException failed)
                throw failed;
        }
        return block;
    }

    /// <summary>Reads what remains of the script, counting its writes, and throws the error of its first statement that failed.</summary>
    public async Task SkipToTheEndAsync(CancellationToken cancellationToken)
    {
        AmbesaSqlException? first = null;
        ProviderScriptPart? part = await run.NextPartAsync(cancellationToken);
        while(part is not null)
        {
            if(part.Kind == ProviderScriptPartKind.StatementEnded)
                first ??= Counted(part.Ended!);
            part = await run.NextPartAsync(cancellationToken);
        }
        if(first is not null)
            throw first;
    }

    /// <summary>Stops the script: the statement in course gives 57014, and the rest does not run.</summary>
    public void Cancel() => run.Cancel();

    public async Task EndAsync()
    {
        await run.EndAsync();
        ResultEnded = true;
    }

    private AmbesaSqlException? Counted(SqlStatementResult result)
    {
        if(result.Error is null && Writes.Contains(result.Kind))
            RecordsAffected = Math.Max(RecordsAffected, 0) + result.AffectedRows;
        foreach(SqlStatementCondition condition in result.Conditions.Where(condition => condition.SqlState.StartsWith("01", StringComparison.Ordinal)))
            connection.OnInfoMessage(condition);
        return result.Error is SqlStatementError error ? run.ExceptionOf(error) : null;
    }
}
