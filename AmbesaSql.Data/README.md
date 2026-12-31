# AmbesaSql.Data

The ADO.NET provider of [AmbesaSQL®](https://ambesasql.com), the SQL database that returns complete objects as nested JSON.

- `AmbesaSqlConnection`, `AmbesaSqlCommand`, `AmbesaSqlDataReader`, `AmbesaSqlTransaction` and `AmbesaSqlDataSource`, on the classes of `System.Data.Common`.
- It works with what already speaks ADO.NET: Dapper, and the tools that accept a `DbProviderFactory`.
- The same code for AmbesaSQL® Server and for the engine inside the application: only the connection string changes.

```
dotnet add package AmbesaSql.Data
```

It needs .NET 11. On its own, it works with AmbesaSQL® Server. For the engine inside the application it also needs the package `AmbesaSql.Data.Embedded`.

## Example

```csharp
using System.Data.Common;
using AmbesaSql.Data;

await using AmbesaSqlConnection connection = new AmbesaSqlConnection("Host=db.example.com;Database=Shop;Username=ana;Password=...");
await connection.OpenAsync();

await using AmbesaSqlCommand command = connection.CreateCommand();
command.CommandText = "SELECT Id, Name FROM Customers WHERE City = @city";
command.Parameters.AddWithValue("city", "Girona");

await using DbDataReader reader = await command.ExecuteReaderAsync();
while (await reader.ReadAsync())
{
    Console.WriteLine($"{reader.GetInt32(0)}: {reader.GetString(1)}");
}
```

## With dependency injection

```csharp
builder.Services.AddAmbesaSqlDataSource("Host=db.example.com;Database=Shop;Username=ana;Password=...");
```

It registers the `AmbesaSqlDataSource` for the whole application and one `AmbesaSqlConnection` per scope, also as `DbDataSource` and `DbConnection`.

The connection string, the parameters, the types and the errors are explained at <https://docs.ambesasql.com/ado-net>.

## License

Its use is governed by the `EULA.txt` of the package. The source is visible in the [repository](https://github.com/ambesasql/ambesasql-data), under its own license.

© Sergi Ortiz Gómez. AmbesaSQL® is a registered trademark.
