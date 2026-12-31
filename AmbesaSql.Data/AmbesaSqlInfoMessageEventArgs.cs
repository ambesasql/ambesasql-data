namespace AmbesaSql.Data;

/// <summary>A warning (class 01) of a statement of a command, when it ends.</summary>
public sealed class AmbesaSqlInfoMessageEventArgs(string sqlState, string message) : EventArgs
{
    public string SqlState { get; } = sqlState;

    public string Message { get; } = message;
}
