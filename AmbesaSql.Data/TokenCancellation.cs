namespace AmbesaSql.Data;

/// <summary>
/// The CancellationToken of a method of ADO.NET: cancelled, the method is OperationCanceledException with that token, as
/// .NET expects, and the QueryCanceledException (57014) of the statement it stopped is inside. Already cancelled, nothing is sent. Cancel and
/// CommandTimeout, which cancel no token, keep their QueryCanceledException.
/// </summary>
internal static class TokenCancellation
{
    public static async Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        T result;
        try
        {
            result = await work();
        }
        catch(QueryCanceledException cancelled) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancelled.Message, cancelled, cancellationToken);
        }
        return result;
    }

    public static Task RunAsync(Func<Task> work, CancellationToken cancellationToken) => RunAsync(async () =>
    {
        await work();
        return true;
    }, cancellationToken);
}
