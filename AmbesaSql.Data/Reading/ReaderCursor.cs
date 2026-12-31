using System.Text.Json;
using AmbesaSql.Data.Commands;

namespace AmbesaSql.Data.Reading;

/// <summary>
/// Where an ADO.NET reader is in the results of its script: the current result, its block of rows
/// and its row. It holds one block at a time and asks for the next when the rows of this one end; NextResult drops what remains of the
/// current result, and closing reads and drops the rest of the script, throwing the error of a statement behind.
/// </summary>
internal sealed class ReaderCursor
{
    private readonly ScriptResults Results;
    private RowBlock? Block;

    public ReaderCursor(ScriptResults scriptResults, string? firstBlock)
    {
        Results = scriptResults;
        StartResult(firstBlock);
    }

    public ResultColumns Columns { get; private set; } = ResultColumns.None;

    public bool HasRows { get; private set; }

    /// <summary>Whether the reader is on a result with rows, which it never is in a script without any statement that gives rows.</summary>
    public bool IsOnAResult { get; private set; }

    public bool IsClosed { get; private set; }

    /// <summary>Changes each time the reader leaves its row, so a stream of a value of that row knows it is no longer valid.</summary>
    public long RowVersion { get; private set; }

    public int RecordsAffected => Results.RecordsAffected;

    public JsonSerializerOptions Options => SqlRowsConverter.OptionsFor(null, Results.OutputNames);

    /// <summary>The row the reader is on; without one, or closed, 24000.</summary>
    public JsonElement Row => IsClosed ? throw Closed()
        : Block?.Current ?? throw new DataReaderStateException("The reader has no current row: call Read first, and read only while it gives true.");

    public async Task<bool> ReadAsync(CancellationToken cancellationToken)
    {
        if(IsClosed)
            throw Closed();
        await StopIfCancelledAsync(cancellationToken);
        bool moved = Block?.MoveNext() == true;
        RowVersion++;
        while(!moved && !Results.ResultEnded)
        {
            string? next = await NextBlockAsync(cancellationToken);
            if(next is not null)
            {
                Block?.Dispose();
                Block = RowBlock.Of(next);
                moved = Block.MoveNext();
            }
        }
        return moved;
    }

    public async Task<bool> NextResultAsync(CancellationToken cancellationToken)
    {
        if(IsClosed)
            throw Closed();
        await StopIfCancelledAsync(cancellationToken);
        RowVersion++;
        while(!Results.ResultEnded)
            await NextBlockAsync(cancellationToken);
        Block?.Dispose();
        Block = null;
        string? first = await FirstBlockOfTheNextAsync(cancellationToken);
        StartResult(first);
        return first is not null;
    }

    public async Task CloseAsync()
    {
        if(!IsClosed)
        {
            IsClosed = true;
            RowVersion++;
            Block?.Dispose();
            Block = null;
            try
            {
                await Results.SkipToTheEndAsync(CancellationToken.None);
            }
            finally
            {
                await Results.EndAsync();
            }
        }
    }

    // Apart from the methods that read each row, so that a row of the block in memory allocates nothing for its token.
    private Task<string?> NextBlockAsync(CancellationToken cancellationToken) => TokenCancellation.RunAsync(() => Results.NextBlockAsync(cancellationToken), cancellationToken);

    private Task<string?> FirstBlockOfTheNextAsync(CancellationToken cancellationToken) => TokenCancellation.RunAsync(() => Results.NextResultAsync(cancellationToken), cancellationToken);

    /// <summary>A token cancelled between two rows stops the script, so that closing the reader does not run the rest of it.</summary>
    private async Task StopIfCancelledAsync(CancellationToken cancellationToken)
    {
        if(cancellationToken.IsCancellationRequested)
        {
            Results.Cancel();
            await Results.EndAsync();
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    private void StartResult(string? firstBlock)
    {
        Block = firstBlock is null ? null : RowBlock.Of(firstBlock);
        Columns = firstBlock is null ? ResultColumns.None : ResultColumns.Of(Results.Columns);
        HasRows = Block?.Count > 0;
        IsOnAResult = firstBlock is not null;
    }

    private static DataReaderStateException Closed() => new DataReaderStateException("The reader is closed: run the command again to read its rows.");
}
