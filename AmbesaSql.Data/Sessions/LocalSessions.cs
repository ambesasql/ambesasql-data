using System.Reflection;

namespace AmbesaSql.Data.Sessions;

/// <summary>
/// Finds the package AmbesaSql.Data.Embedded by the name of its assembly, once per process,
/// so that a connection string without Host works with only the string when the package is installed.
/// </summary>
internal static class LocalSessions
{
    public const string ASSEMBLY_NAME = "AmbesaSql.Data.Embedded";
    private const string TYPE_NAME = "AmbesaSql.Data.Embedded.EmbeddedSessions";

    private static readonly Lazy<ILocalSessions?> Found = new Lazy<ILocalSessions?>(() => Find(ASSEMBLY_NAME));

    public static ILocalSessions? Installed => Found.Value;

    /// <summary>The sessions of the assembly of that name, or null when it is not there.</summary>
    public static ILocalSessions? Find(string assemblyName)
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
        return type is null ? null : (ILocalSessions?)Activator.CreateInstance(type, nonPublic: true);
    }
}
