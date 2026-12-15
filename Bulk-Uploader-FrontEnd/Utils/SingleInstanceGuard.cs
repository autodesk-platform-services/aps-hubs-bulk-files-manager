namespace Bulk_Uploader_Electron.Utils;

internal sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Global\Autodesk.ApsHubsBulkFileManager.SingleInstance";
    private readonly Mutex _mutex;
    private readonly bool _ownsMutex;

    private SingleInstanceGuard(Mutex mutex, bool ownsMutex)
    {
        _mutex = mutex;
        _ownsMutex = ownsMutex;
    }

    internal static bool TryAcquire(out SingleInstanceGuard? guard, out string? failureMessage)
    {
        guard = null;
        failureMessage = null;
        var createdNew = false;
        Mutex mutex;

        try
        {
            mutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out createdNew);
        }
        catch
        {
            failureMessage = "Could not verify a single running instance. Close any other Bulk File Manager windows and try again.";
            return false;
        }

        if (!createdNew)
        {
            mutex.Dispose();
            failureMessage =
                "Bulk File Manager is already running (or did not exit cleanly).\r\n\r\n" +
                "Open Task Manager, end any Bulk-File-Manager.exe process, then start again.\r\n\r\n" +
                "If the problem continues, reboot or check that port 8083 is free.";
            return false;
        }

        guard = new SingleInstanceGuard(mutex, ownsMutex: true);
        return true;
    }

    public void Dispose()
    {
        if (!_ownsMutex)
        {
            return;
        }

        try
        {
            _mutex.ReleaseMutex();
        }
        catch
        {
            // ignored on shutdown
        }

        _mutex.Dispose();
    }
}