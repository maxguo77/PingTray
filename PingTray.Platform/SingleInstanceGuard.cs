using System.Runtime.Versioning;

namespace PingTray.Platform;

/// <summary>Owns a named Windows mutex for the lifetime of the primary process.</summary>
[SupportedOSPlatform("windows")]
public sealed class SingleInstanceGuard : IDisposable
{
    private Mutex? _mutex;

    public bool IsPrimary { get; }

    public SingleInstanceGuard(string mutexName)
    {
        var mutex = new Mutex(initiallyOwned: true, mutexName, out var createdNew);
        IsPrimary = createdNew;
        if (createdNew)
        {
            _mutex = mutex;
        }
        else
        {
            mutex.Dispose();
        }
    }

    public void Dispose()
    {
        var mutex = Interlocked.Exchange(ref _mutex, null);
        if (mutex is null)
        {
            return;
        }

        mutex.ReleaseMutex();
        mutex.Dispose();
    }
}
