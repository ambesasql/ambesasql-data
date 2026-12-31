using System.Text.Json;
using AmbesaSql.Entities.Interfaces.Blobs;

namespace AmbesaSql.Data.Sessions;

/// <summary>
/// The session of an open connection, remote or local: its scripts by parts for the
/// reader, the statements of the connection itself, QueryAsync of the command and the BLOB streams.
/// </summary>
public interface IProviderSession : IBlobStreams, IAsyncDisposable
{
    string ServerVersion { get; }

    /// <summary>With <paramref name="singleStatement"/>, a text with more than one statement is refused and nothing of it runs.</summary>
    Task<IProviderScript> StartScriptAsync(string sql, Dictionary<string, object?>? parameters, bool singleStatement);

    Task ExecuteNonQueryAsync(string sql, CancellationToken cancellationToken);

    Task<IReadOnlyList<T>> QueryAsync<T>(string sql, Dictionary<string, object?>? parameters, JsonSerializerOptions? options, CancellationToken cancellationToken);
}
