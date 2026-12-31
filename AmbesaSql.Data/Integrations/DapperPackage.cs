using System.Reflection;

namespace AmbesaSql.Data.Integrations;

/// <summary>
/// Finds the package AmbesaSql.Dapper by the name of its assembly and adds its type handlers to Dapper, once per process, when the first
/// AmbesaSqlConnection is created: on creating and not on opening, because Dapper prepares
/// the parameters before it opens a closed connection. Nothing to call, and nothing when the package is not installed.
/// </summary>
internal static class DapperPackage
{
    public const string ASSEMBLY_NAME = "AmbesaSql.Dapper";
    private const string TYPE_NAME = "AmbesaSql.Dapper.TypeHandlers.DapperTypeHandlers";

    private static readonly Lazy<bool> Added = new Lazy<bool>(() => AddTypeHandlersOf(ASSEMBLY_NAME));

    /// <summary>True when the package is installed and its handlers are added; the first call adds them.</summary>
    public static bool AddTypeHandlersOnce() => Added.Value;

    /// <summary>Adds the type handlers of the assembly of that name; false when it is not there.</summary>
    public static bool AddTypeHandlersOf(string assemblyName)
    {
        Assembly? assembly;
        try
        {
            assembly = Assembly.Load(new AssemblyName(assemblyName));
        }
        catch(FileNotFoundException)
        {
            assembly = null;
        }
        Type? type = assembly?.GetType(TYPE_NAME);
        IDapperTypeHandlers? handlers = type is null ? null : (IDapperTypeHandlers?)Activator.CreateInstance(type, nonPublic: true);
        handlers?.Add();
        return handlers is not null;
    }
}
