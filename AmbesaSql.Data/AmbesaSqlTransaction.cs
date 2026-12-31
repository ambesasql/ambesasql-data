namespace AmbesaSql.Data;

/// <summary>
/// A transaction of the session of a connection: BEGIN when it starts, and COMMIT or
/// ROLLBACK, with the errors of the engine. Disposing it unfinished rolls it back; once finished, its Connection is null. Its isolation is
/// the serializable one of the engine, whatever level of the standard began it. Save, Rollback(name) and Release are SAVEPOINT, ROLLBACK TO
/// SAVEPOINT and RELEASE SAVEPOINT, with the name between backticks; once finished they are InvalidOperationException.
/// </summary>
public sealed class AmbesaSqlTransaction : DbTransaction
{
    private readonly AmbesaSqlConnection Owner;
    private bool Finished;

    internal AmbesaSqlTransaction(AmbesaSqlConnection owner)
    {
        Owner = owner;
    }

    public new AmbesaSqlConnection? Connection => Finished ? null : Owner;

    public override IsolationLevel IsolationLevel => IsolationLevel.Serializable;

    public override bool SupportsSavepoints => true;

    protected override DbConnection? DbConnection => Connection;

    public override void Commit() => Synchronously.Wait(CommitAsync());

    public override Task CommitAsync(CancellationToken cancellationToken = default) => TokenCancellation.RunAsync(() => EndAsync("COMMIT", cancellationToken), cancellationToken);

    public override void Rollback() => Synchronously.Wait(RollbackAsync());

    /// <summary>It runs whatever the token says, as ROLLBACK in the engine: who cancelled its work still needs to undo it.</summary>
    public override Task RollbackAsync(CancellationToken cancellationToken = default) => EndAsync("ROLLBACK", CancellationToken.None);

    public override void Save(string savepointName) => Synchronously.Wait(SaveAsync(savepointName));

    public override Task SaveAsync(string savepointName, CancellationToken cancellationToken = default) =>
        SavepointStatementAsync("SAVEPOINT", savepointName, cancellationToken);

    public override void Rollback(string savepointName) => Synchronously.Wait(RollbackAsync(savepointName));

    public override Task RollbackAsync(string savepointName, CancellationToken cancellationToken = default) =>
        SavepointStatementAsync("ROLLBACK TO SAVEPOINT", savepointName, cancellationToken);

    public override void Release(string savepointName) => Synchronously.Wait(ReleaseAsync(savepointName));

    public override Task ReleaseAsync(string savepointName, CancellationToken cancellationToken = default) =>
        SavepointStatementAsync("RELEASE SAVEPOINT", savepointName, cancellationToken);

    public override async ValueTask DisposeAsync()
    {
        if(!Finished && Owner.State == ConnectionState.Open)
            await RollbackAsync();
        Finished = true;
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing && !Finished && Owner.State == ConnectionState.Open)
            Rollback();
        Finished = true;
        base.Dispose(disposing);
    }

    /// <summary>COMMIT or ROLLBACK on the session; after it finished, the engine gives its own error (25P01), since the session has no transaction. Cancelled before it began, the transaction is still there to roll back.</summary>
    private async Task EndAsync(string statement, CancellationToken cancellationToken)
    {
        Finished = true;
        try
        {
            await Owner.OpenSession("ending its transaction").ExecuteNonQueryAsync(statement, cancellationToken);
        }
        catch(QueryCanceledException)
        {
            Finished = false;
            throw;
        }
    }

    private async Task SavepointStatementAsync(string statement, string savepointName, CancellationToken cancellationToken)
    {
        if(Finished)
            throw new InvalidOperationException("The transaction has already been committed or rolled back.");
        ArgumentException.ThrowIfNullOrWhiteSpace(savepointName);
        string delimited = "`" + savepointName.Replace("`", string.Empty) + "`";
        await TokenCancellation.RunAsync(() => Owner.OpenSession("using a savepoint of its transaction").ExecuteNonQueryAsync($"{statement} {delimited}", cancellationToken), cancellationToken);
    }
}
