using AmbesaSql.Client.Sessions;

namespace AmbesaSql.Data.Sessions;

/// <summary>A script read by parts from the server, through the session of the client, with CANCEL to stop it.</summary>
internal sealed class RemoteProviderScript(IRemoteScript script) : IProviderScript
{
    public async Task<ProviderScriptPart?> NextPartAsync()
    {
        ScriptPart? part = await script.NextPartAsync();
        return part?.Kind switch
        {
            ScriptPartKind.StatementStarted => ProviderScriptPart.OfStart(part.Started!.OutputNames, part.Started.Columns),
            ScriptPartKind.Rows => ProviderScriptPart.OfRows(part.Rows!),
            ScriptPartKind.StatementEnded => ProviderScriptPart.OfEnd(part.Ended!),
            _ => null
        };
    }

    public void Cancel() => script.Cancel();

    public Task EndAsync() => script.EndAsync();
}
