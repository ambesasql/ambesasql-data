namespace AmbesaSql.Data.Connections;

/// <summary>The errors of using a connection in the wrong state: already open is 08002, closed is 08003.</summary>
internal static class ConnectionStates
{
    private const string CONNECTION_NAME_IN_USE = "08002";
    private const string CONNECTION_DOES_NOT_EXIST = "08003";

    public static ServerConnectionException AlreadyOpen(string action) =>
        new ServerConnectionException(CONNECTION_NAME_IN_USE, $"The connection is already open, so it cannot {action}; close it first.");

    public static ServerConnectionException Closed(string action) =>
        new ServerConnectionException(CONNECTION_DOES_NOT_EXIST, $"The connection is closed: open it before {action}.");
}
