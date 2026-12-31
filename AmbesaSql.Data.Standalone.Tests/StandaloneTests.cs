namespace AmbesaSql.Data.Standalone.Tests;

/// <summary>
/// AmbesaSql.Data installed alone, without AmbesaSql.Data.Embedded nor AmbesaSql.Dapper:
/// a string without Host asks for the package of the embedded engine, and a connection to a server works without either of them.
/// </summary>
public class StandaloneTests
{
    [Fact]
    public void Without_the_package_of_the_embedded_engine_a_string_without_Host_asks_for_it()
    {
        InvalidConnectionStringException refused = Assert.Throws<InvalidConnectionStringException>(() => new AmbesaSqlConnection("Database=Shop"));

        Assert.Contains("AmbesaSql.Data.Embedded", refused.Message);
        Assert.Equal("22023", refused.SqlState);
    }

    [Fact]
    public void Without_the_packages_a_connection_to_a_server_is_created_and_nothing_else_happens()
    {
        using AmbesaSqlConnection connection = new AmbesaSqlConnection("Host=localhost;Username=ana;Password=secret");

        Assert.Equal(ConnectionState.Closed, connection.State);
        Assert.DoesNotContain(AppDomain.CurrentDomain.GetAssemblies(),
            assembly => assembly.GetName().Name is "AmbesaSql.Dapper" or "AmbesaSql.Data.Embedded");
    }
}
