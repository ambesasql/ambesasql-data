using System.Runtime.CompilerServices;

namespace AmbesaSql.Data;

/// <summary>
/// The synchronous methods of ADO.NET wait for the asynchronous ones, so that
/// the synchronous methods of Dapper, the report designers and the tools of DbProviderFactory work. In the browser, which only the engine of
/// the DI on its storage reaches, one that would have to wait is <see cref="SynchronousCallException"/>, which asks for the method Async;
/// one whose work already ended returns, since there is nothing to wait for.
/// </summary>
internal static class Synchronously
{
    public static void Wait(Task work, [CallerMemberName] string methodName = "")
    {
        ThrowInTheBrowser(work, methodName);
        work.GetAwaiter().GetResult();
    }

    public static T Wait<T>(Task<T> work, [CallerMemberName] string methodName = "")
    {
        ThrowInTheBrowser(work, methodName);
        return work.GetAwaiter().GetResult();
    }

    // The browser cannot wait, but a method whose asynchronous work already ended has nothing to wait for: the Dispose of a reader read to its end, which
    // Dapper calls without await.
    private static void ThrowInTheBrowser(Task work, string methodName)
    {
        if(OperatingSystem.IsBrowser() && !work.IsCompleted)
            throw new SynchronousCallException(methodName);
    }
}
