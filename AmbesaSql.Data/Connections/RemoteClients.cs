using System.Collections.Concurrent;
using AmbesaSql.Client;
using AmbesaSql.Client.ConnectionStrings;

namespace AmbesaSql.Data.Connections;

/// <summary>
/// One AmbesaSqlClient per connection string, by its exact text, kept for the whole process, as the pools of Npgsql: the connections with
/// the same string share the pool of that client.
/// </summary>
internal static class RemoteClients
{
    private static readonly ConcurrentDictionary<string, Lazy<AmbesaSqlClient>> ClientsByConnectionString = new ConcurrentDictionary<string, Lazy<AmbesaSqlClient>>();

    public static AmbesaSqlClient For(string connectionString, ClientSettings settings) =>
        ClientsByConnectionString.GetOrAdd(connectionString, _ => new Lazy<AmbesaSqlClient>(() => new AmbesaSqlClient(settings))).Value;
}
