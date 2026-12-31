using AmbesaSql.Client.ConnectionStrings;
using AmbesaSql.Data.Sessions;

namespace AmbesaSql.Data.Connections;

/// <summary>
/// Reads the connection string of a connection: with Host, with the code of the
/// client; without it, for the engine embedded in the application, which the package AmbesaSql.Data.Embedded adds, or the error that asks for it.
/// </summary>
internal static class ConnectionStrings
{
    public static ConnectionSettings Read(string connectionString) => Read(connectionString, LocalSessions.Installed);

    public static ConnectionSettings Read(string connectionString, ILocalSessions? installed)
    {
        List<KeyValuePair<string, string>> pairs = ConnectionStringPairs.Read(connectionString);
        bool hasHost = pairs.Any(pair => ConnectionStringKeys.NameOf(pair.Key) == ConnectionStringKeys.HOST);
        if(!hasHost && installed is null)
            throw new InvalidConnectionStringException(ConnectionStringKeys.HOST, $"The connection string has no {ConnectionStringKeys.HOST}, so it is for the engine "
                + $"embedded in the application, which the package AmbesaSql.Data.Embedded adds: install it, or give the {ConnectionStringKeys.HOST} of the server.");
        return hasHost ? new ConnectionSettings(ClientSettings.Parse(connectionString), null) : new ConnectionSettings(null, LocalConnectionStrings.Read(pairs));
    }
}
