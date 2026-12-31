using AmbesaSql.Client.ConnectionStrings;

namespace AmbesaSql.Data.Connections;

/// <summary>What a connection string says: with Host, the settings of the client; without it, those of the embedded engine.</summary>
internal sealed record ConnectionSettings(ClientSettings? Remote, LocalConnectionSettings? Local);
