using AmbesaSql.Client.Sessions;
using AmbesaSql.Data.Sessions;

namespace AmbesaSql.Data.Connections;

/// <summary>
/// Opens the session of a connection: remotely, one of the pool of the client of its
/// string; locally, one of the engine of the DI, when the connection comes from AddAmbesaSqlDataSource, or of the engine of the process.
/// </summary>
internal static class ConnectionSessions
{
    public static async Task<IProviderSession> OpenAsync(string connectionString, ConnectionSettings settings, IServiceProvider? engineServices)
    {
        IProviderSession session = settings.Remote is not null
            ? new RemoteProviderSession((IRemoteScriptSession)await RemoteClients.For(connectionString, settings.Remote).OpenAsync())
            : await LocalSessions.Installed!.OpenAsync(settings.Local!, engineServices);
        return session;
    }

    /// <summary>Gives back the session that nobody waits for any more, because the token of its Open was cancelled, when it ends opening.</summary>
    public static async Task GiveBackAsync(Task<IProviderSession> opening)
    {
        try
        {
            await using IProviderSession session = await opening;
        }
        catch(AmbesaSqlException)
        {
        }
    }
}
