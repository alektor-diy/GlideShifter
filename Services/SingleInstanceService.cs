namespace GlideShifter.Services;

internal sealed class SingleInstanceService : IDisposable
{
    private const string MutexName = @"Local\GlideShifter.SingleInstance";
    private const string ShowSettingsEventName = @"Local\GlideShifter.ShowSettings";
    private readonly LogService _log;
    private readonly Mutex _mutex = new(false, MutexName);
    private EventWaitHandle? _showSettingsEvent;
    private RegisteredWaitHandle? _registeredWaitHandle;
    private bool _ownsMutex;

    public SingleInstanceService(LogService log)
    {
        _log = log;
    }

    public event EventHandler? ShowSettingsRequested;

    public bool TryStart()
    {
        _ownsMutex = _mutex.WaitOne(TimeSpan.Zero);
        if (!_ownsMutex)
        {
            return false;
        }

        _showSettingsEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSettingsEventName);
        _registeredWaitHandle = ThreadPool.RegisterWaitForSingleObject(
            _showSettingsEvent,
            (_, _) => ShowSettingsRequested?.Invoke(this, EventArgs.Empty),
            null,
            Timeout.InfiniteTimeSpan,
            executeOnlyOnce: false);
        return true;
    }

    public void SignalExistingInstance()
    {
        try
        {
            using var existingEvent = EventWaitHandle.OpenExisting(ShowSettingsEventName);
            existingEvent.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            _log.Info("Another instance is running, but the activation event was not found.");
        }
    }

    public void Dispose()
    {
        _registeredWaitHandle?.Unregister(null);
        _showSettingsEvent?.Dispose();
        if (_ownsMutex)
        {
            _mutex.ReleaseMutex();
        }

        _mutex.Dispose();
    }
}
