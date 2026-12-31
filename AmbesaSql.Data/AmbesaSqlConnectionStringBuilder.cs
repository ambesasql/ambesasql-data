using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AmbesaSql.Client.ConnectionStrings;
using AmbesaSql.Protocol;

namespace AmbesaSql.Data;

/// <summary>
/// The connection string of the provider, which remotely is the one of the client: one property per key, the
/// aliases in the indexer (builder["Server"] is Host), and an unknown key refused when it is given. The values are checked when a
/// connection reads the string, with the code of the client.
/// </summary>
public sealed class AmbesaSqlConnectionStringBuilder : DbConnectionStringBuilder
{
    public AmbesaSqlConnectionStringBuilder()
    {
    }

    public AmbesaSqlConnectionStringBuilder(string connectionString)
    {
        ConnectionString = connectionString;
    }

    /// <summary>The value of a key or of its alias, or null when it is not written; an unknown key is InvalidConnectionStringException.</summary>
    [AllowNull]
    public override object this[string keyword]
    {
        get => base.TryGetValue(NameOf(keyword), out object? value) ? value : null!;
        set => base[NameOf(keyword)] = value;
    }

    public string? Host { get => Text(ConnectionStringKeys.HOST); set => this[ConnectionStringKeys.HOST] = value; }

    public int Port { get => Number(ConnectionStringKeys.PORT, FixedValues.DEFAULT_PORT); set => this[ConnectionStringKeys.PORT] = value; }

    public string? Database { get => Text(ConnectionStringKeys.DATABASE); set => this[ConnectionStringKeys.DATABASE] = value; }

    public string? Username { get => Text(ConnectionStringKeys.USERNAME); set => this[ConnectionStringKeys.USERNAME] = value; }

    public string? Password { get => Text(ConnectionStringKeys.PASSWORD); set => this[ConnectionStringKeys.PASSWORD] = value; }

    public string? ApplicationName { get => Text(ConnectionStringKeys.APPLICATION_NAME); set => this[ConnectionStringKeys.APPLICATION_NAME] = value; }

    public int Timeout { get => Number(ConnectionStringKeys.TIMEOUT, ClientSettings.DEFAULT_TIMEOUT_SECONDS); set => this[ConnectionStringKeys.TIMEOUT] = value; }

    public string? CertificateFingerprint { get => Text(ConnectionStringKeys.CERTIFICATE_FINGERPRINT); set => this[ConnectionStringKeys.CERTIFICATE_FINGERPRINT] = value; }

    public bool Pooling { get => Boolean(ConnectionStringKeys.POOLING, PoolSettings.Default.Pooling); set => this[ConnectionStringKeys.POOLING] = value; }

    public int MaximumPoolSize { get => Number(ConnectionStringKeys.MAXIMUM_POOL_SIZE, PoolSettings.Default.MaximumPoolSize); set => this[ConnectionStringKeys.MAXIMUM_POOL_SIZE] = value; }

    public int ConnectionIdleLifetime
    {
        get => Number(ConnectionStringKeys.CONNECTION_IDLE_LIFETIME, (int)PoolSettings.Default.ConnectionIdleLifetime.TotalSeconds);
        set => this[ConnectionStringKeys.CONNECTION_IDLE_LIFETIME] = value;
    }

    public int Keepalive { get => Number(ConnectionStringKeys.KEEPALIVE, (int)PoolSettings.Default.Keepalive.TotalSeconds); set => this[ConnectionStringKeys.KEEPALIVE] = value; }

    public bool AdminEntry { get => Boolean(ConnectionStringKeys.ADMIN_ENTRY, false); set => this[ConnectionStringKeys.ADMIN_ENTRY] = value; }

    /// <summary>Read Only: remotely, a read-only connection of the client; locally, a session of the engine opened locked in read only.</summary>
    public bool ReadOnly { get => Boolean(ConnectionStringKeys.READ_ONLY, false); set => this[ConnectionStringKeys.READ_ONLY] = value; }

    /// <summary>Single Statement: each command admits one statement, unless the connection or the command says otherwise in the code.</summary>
    public bool SingleStatement { get => Boolean(ConnectionStringKeys.SINGLE_STATEMENT, false); set => this[ConnectionStringKeys.SINGLE_STATEMENT] = value; }

    public override bool ContainsKey(string keyword) => ConnectionStringKeys.NameOf(keyword) is string name && base.ContainsKey(name);

    public override bool Remove(string keyword) => ConnectionStringKeys.NameOf(keyword) is string name && base.Remove(name);

    public override bool ShouldSerialize(string keyword) => ConnectionStringKeys.NameOf(keyword) is string name && base.ShouldSerialize(name);

    public override bool TryGetValue(string keyword, [NotNullWhen(true)] out object? value)
    {
        value = null;
        return ConnectionStringKeys.NameOf(keyword) is string name && base.TryGetValue(name, out value);
    }

    private static string NameOf(string keyword) =>
        ConnectionStringKeys.NameOf(keyword ?? string.Empty)
            ?? throw new InvalidConnectionStringException(keyword, $"The connection string has the key '{keyword?.Trim()}', which the client does not know; "
                + $"its keys are {ConnectionStringKeys.AllNames}.");

    private string? Text(string name) => base.TryGetValue(name, out object? value) ? Convert.ToString(value, CultureInfo.InvariantCulture) : null;

    private int Number(string name, int byDefault)
    {
        string? written = Text(name);
        return written is null ? byDefault
            : int.TryParse(written, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number
            : throw new InvalidConnectionStringException(name, $"{name} is a whole number.");
    }

    private bool Boolean(string name, bool byDefault)
    {
        string? written = Text(name);
        return written is null ? byDefault
            : bool.TryParse(written.Trim(), out bool value) ? value
            : throw new InvalidConnectionStringException(name, $"{name} is true or false.");
    }
}
