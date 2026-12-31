using System.Text;

namespace AmbesaSql.Data.Commands;

/// <summary>
/// ExecuteJsonAsync: the rows of the statement of the script that gives rows, as the engine
/// writes them, into the stream of the caller block by block, so the result is never whole in memory. A second statement with rows is
/// 42601 on reaching it, with the first already written, and a script with none, 42601 at its end, writing nothing.
/// </summary>
internal static class JsonResultWriter
{
    private const string CALLER = "ExecuteJsonAsync";

    public static async Task WriteAsync(ScriptResults results, Stream destination, CancellationToken cancellationToken)
    {
        string? block = await results.NextResultAsync(cancellationToken)
            ?? throw new SqlSyntaxException($"{CALLER} writes the rows of a statement that returns them: a SELECT, or an INSERT, UPDATE or DELETE with RETURNING, and the script has none.");
        bool written = false;
        await WriteAsync(destination, "[", cancellationToken);
        while(block is not null)
        {
            string rows = RowsOf(block);
            if(rows.Length > 0)
            {
                await WriteAsync(destination, written ? "," + rows : rows, cancellationToken);
                written = true;
            }
            block = await results.NextBlockAsync(cancellationToken);
        }
        await WriteAsync(destination, "]", cancellationToken);
        if(await results.NextResultAsync(cancellationToken) is not null)
            throw new SqlSyntaxException($"{CALLER} writes the rows of one statement, and the script has another that returns rows; read several results with ExecuteReader and NextResult.");
    }

    /// <summary>The rows of a block, the JSON array of a ROWS, without its brackets.</summary>
    private static string RowsOf(string block)
    {
        string array = block.Trim();
        return array[1..^1].Trim();
    }

    private static async Task WriteAsync(Stream destination, string text, CancellationToken cancellationToken) =>
        await destination.WriteAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
}
