using AmbesaSql.Client.ConnectionStrings;

namespace AmbesaSql.Data.Connections;

/// <summary>
/// Reads a connection string without Host, for the engine embedded in the application: only
/// Database, Username, Password, Read Only and Single Statement; any other key of the client is a key of the server. The engine says whether a user may enter without a database, since only it knows the name of the admin.
/// </summary>
internal static class LocalConnectionStrings
{
    private static readonly string[] LocalKeys =
        [ConnectionStringKeys.DATABASE, ConnectionStringKeys.USERNAME, ConnectionStringKeys.PASSWORD, ConnectionStringKeys.READ_ONLY, ConnectionStringKeys.SINGLE_STATEMENT];

    public static LocalConnectionSettings Read(IEnumerable<KeyValuePair<string, string>> pairs)
    {
        Dictionary<string, string> values = new Dictionary<string, string>();
        foreach(KeyValuePair<string, string> pair in pairs)
        {
            string key = LocalKeyOf(pair.Key);
            if(!values.TryAdd(key, pair.Value))
                throw new InvalidConnectionStringException(key, $"The connection string gives {key} twice (also by its alias: {ConnectionStringKeys.AliasesOf(key)}); give it once.");
        }
        string? database = ValueOf(values, ConnectionStringKeys.DATABASE);
        string? username = ValueOf(values, ConnectionStringKeys.USERNAME);
        string? password = ValueOf(values, ConnectionStringKeys.PASSWORD);
        if(username is null && password is not null)
            throw new InvalidConnectionStringException(ConnectionStringKeys.USERNAME,
                $"The connection string gives {ConnectionStringKeys.PASSWORD} without {ConnectionStringKeys.USERNAME}: a user of the embedded engine enters with both.");
        if(username is not null && password is null)
            throw new InvalidConnectionStringException(ConnectionStringKeys.PASSWORD,
                $"The connection string gives {ConnectionStringKeys.USERNAME} without {ConnectionStringKeys.PASSWORD}: a user of the embedded engine enters with both.");
        return new LocalConnectionSettings(database, username, password, ConnectionStringBooleans.Of(values, ConnectionStringKeys.READ_ONLY),
            ConnectionStringBooleans.Of(values, ConnectionStringKeys.SINGLE_STATEMENT));
    }

    private static string LocalKeyOf(string written)
    {
        string key = ConnectionStringKeys.NameOf(written)
            ?? throw new InvalidConnectionStringException(written, $"The connection string has the key '{written.Trim()}', which the provider does not know; without "
                + $"{ConnectionStringKeys.HOST} its keys are {string.Join(", ", LocalKeys)}.");
        return LocalKeys.Contains(key) ? key
            : throw new InvalidConnectionStringException(key, $"The connection string has no {ConnectionStringKeys.HOST}, so it is for the engine embedded in the application, "
                + $"and {key} is a key of the server: remove it, or give the {ConnectionStringKeys.HOST} of the server.");
    }

    private static string? ValueOf(Dictionary<string, string> values, string key) => values.GetValueOrDefault(key) is { Length: > 0 } value ? value : null;
}
