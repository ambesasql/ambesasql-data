# AmbesaSQL® ADO.NET provider

The ADO.NET provider (`AmbesaSqlConnection`, `AmbesaSqlCommand`, `AmbesaSqlDataSource`), for the server or for the engine inside the application (with `AmbesaSql.Data.Embedded`).

| Project | How you get it |
|---|---|
| `AmbesaSql.Data` | NuGet: `AmbesaSql.Data` |

Its tests are in the same solution: `AmbesaSql.Data.Standalone.Tests`, which need neither a server nor an engine. They test the project of this repository, not its package: `dotnet test`.

## Building

```
dotnet build
```

It needs the .NET 11 SDK. `AmbesaSql.Client` and `AmbesaSql.Objects`, the packages of AmbesaSQL® it references, come from nuget.org.

## License

The source is visible, not free: you may read it, not use, change or redistribute it. See [LICENSE.md](LICENSE.md). What is compiled from it is used under the EULA ([EULA.txt](EULA.txt)).

© Sergi Ortiz Gómez. AmbesaSQL® is a registered trademark.