using AmbesaSql.Data.Connections;

namespace AmbesaSql.Data.Sessions;

/// <summary>
/// The sessions of the engine embedded in the application, which the package AmbesaSql.Data.Embedded gives:
/// of the engine of the DI when <c>engineServices</c> is given, or of the engine of the process.
/// </summary>
public interface ILocalSessions
{
    Task<IProviderSession> OpenAsync(LocalConnectionSettings settings, IServiceProvider? engineServices);

    /// <summary>InvalidConnectionStringException (22023) when the application did not register the engine with AddAmbesaSql.</summary>
    void ThrowUnlessTheEngineIsRegistered(IServiceProvider engineServices);
}
