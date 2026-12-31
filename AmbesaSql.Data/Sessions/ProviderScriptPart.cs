using AmbesaSql.Protocol.Bodies;

namespace AmbesaSql.Data.Sessions;

/// <summary>
/// A part of a script read by parts: the start of a statement with the naming policy of the keys of its rows and its columns, a
/// block of its rows as a JSON array, or its end as the <see cref="SqlStatementResult"/> without rows.
/// </summary>
public sealed class ProviderScriptPart
{
    private ProviderScriptPart(ProviderScriptPartKind kind, string? outputNames, IReadOnlyList<StatementColumn>? columns, string? rows, SqlStatementResult? ended)
    {
        Kind = kind;
        OutputNames = outputNames;
        Columns = columns;
        Rows = rows;
        Ended = ended;
    }

    public ProviderScriptPartKind Kind { get; }

    public string? OutputNames { get; }

    public IReadOnlyList<StatementColumn>? Columns { get; }

    public string? Rows { get; }

    public SqlStatementResult? Ended { get; }

    public static ProviderScriptPart OfStart(string? outputNames, IReadOnlyList<StatementColumn>? columns) =>
        new ProviderScriptPart(ProviderScriptPartKind.StatementStarted, outputNames, columns, null, null);

    public static ProviderScriptPart OfRows(string rows) => new ProviderScriptPart(ProviderScriptPartKind.Rows, null, null, rows, null);

    public static ProviderScriptPart OfEnd(SqlStatementResult ended) => new ProviderScriptPart(ProviderScriptPartKind.StatementEnded, null, null, null, ended);
}
