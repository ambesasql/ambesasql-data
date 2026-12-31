namespace AmbesaSql.Data.Sessions;

/// <summary>
/// A script in course read by parts: the start of each statement, its blocks of rows and its end.
/// Cancel stops it: the statement in course gives 57014 and the rest does not run. EndAsync reads and drops what remains.
/// </summary>
public interface IProviderScript
{
    /// <summary>The next part, or null after the end of the script.</summary>
    Task<ProviderScriptPart?> NextPartAsync();

    void Cancel();

    Task EndAsync();
}
