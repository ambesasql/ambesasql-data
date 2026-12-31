namespace AmbesaSql.Data.Connections;

/// <summary>
/// What a connection string without Host says: the database, the user of the engine with its password,
/// whether the session is opened locked in read only, and whether each command admits one statement. Whether the user is the admin, only
/// the engine knows.
/// </summary>
public sealed record LocalConnectionSettings(string? Database, string? Username, string? Password, bool ReadOnly = false, bool SingleStatement = false);
