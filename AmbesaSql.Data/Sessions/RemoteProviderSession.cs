using System.Text.Json;
using AmbesaSql.Client.Sessions;

namespace AmbesaSql.Data.Sessions;

/// <summary>A session of the AmbesaSqlClient of the connection string, taken from its pool and given back clean when disposed.</summary>
internal sealed class RemoteProviderSession(IRemoteScriptSession session) : IProviderSession
{
    public string ServerVersion => session.ServerVersion;

    public async Task<IProviderScript> StartScriptAsync(string sql, Dictionary<string, object?>? parameters, bool singleStatement) =>
        new RemoteProviderScript(await session.StartScriptAsync(sql, parameters, CancellationToken.None, singleStatement));

    public Task ExecuteNonQueryAsync(string sql, CancellationToken cancellationToken) => session.ExecuteNonQueryAsync(sql, null, cancellationToken);

    public Task<IReadOnlyList<T>> QueryAsync<T>(string sql, Dictionary<string, object?>? parameters, JsonSerializerOptions? options, CancellationToken cancellationToken) =>
        session.QueryAsync<T>(sql, parameters, options, cancellationToken);

    public Task<bool> CopyBlobToAsync(string tableName, object primaryKey, string columnName, Stream destination, CancellationToken cancellationToken = default) =>
        session.CopyBlobToAsync(tableName, primaryKey, columnName, destination, cancellationToken);

    public Task WriteBlobAsync(string tableName, object primaryKey, string columnName, Stream content, CancellationToken cancellationToken = default) =>
        session.WriteBlobAsync(tableName, primaryKey, columnName, content, cancellationToken);

    public ValueTask DisposeAsync() => session.DisposeAsync();
}
