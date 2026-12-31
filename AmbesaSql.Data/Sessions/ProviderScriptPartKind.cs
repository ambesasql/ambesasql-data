namespace AmbesaSql.Data.Sessions;

/// <summary>What a part of a script is: the start of a statement, a block of its rows, or its end.</summary>
public enum ProviderScriptPartKind
{
    StatementStarted,
    Rows,
    StatementEnded
}
