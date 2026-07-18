using GlideShifter.Hooks;
using GlideShifter.Models;

namespace GlideShifter.Services;

internal sealed class ScrollWorker : IDisposable
{
    private const int TickMilliseconds = 8;
    private const int MaxWheelStepsPerTick = 4;
    private readonly object _settingsLock = new();
    private readonly Thread _thread;
    private readonly ScrollConverter _verticalConverter = new();
    private readonly ScrollConverter _horizontalConverter = new();
    private AppSettings _settings;
    private long _pendingDeltaX;
    private long _pendingDeltaY;
    private volatile bool _active;
    private volatile bool _disposed;

    public ScrollWorker(AppSettings settings)
    {
        _settings = settings.Clone();
        _thread = new Thread(WorkerLoop)
        {
            IsBackground = true,
            Name = "GlideShifter.ScrollWorker"
        };
        _thread.Start();
    }

    public void UpdateSettings(AppSettings settings)
    {
        lock (_settingsLock)
        {
            _settings = settings.Clone();
        }

        Reset();
    }

    public void SetActive(bool active)
    {
        _active = active;
        if (!active)
        {
            Reset();
        }
    }

    public void AddDelta(int deltaX, int deltaY)
    {
        if (!_active)
        {
            return;
        }

        var absX = Math.Abs(deltaX);
        var absY = Math.Abs(deltaY);
        if (absX == 0 && absY == 0)
        {
            return;
        }

        if (absX > absY)
        {
            Interlocked.Add(ref _pendingDeltaX, deltaX);
            return;
        }

        Interlocked.Add(ref _pendingDeltaY, deltaY);
    }

    public void Reset()
    {
        Interlocked.Exchange(ref _pendingDeltaX, 0);
        Interlocked.Exchange(ref _pendingDeltaY, 0);
        _verticalConverter.Reset();
        _horizontalConverter.Reset();
    }

    public void Dispose()
    {
        _disposed = true;
        _active = false;
        if (!_thread.Join(TimeSpan.FromSeconds(1)))
        {
            // The worker is background; avoid blocking shutdown if Windows is already tearing down.
        }
    }

    private void WorkerLoop()
    {
        while (!_disposed)
        {
            Thread.Sleep(TickMilliseconds);
            if (_disposed || !_active)
            {
                continue;
            }

            var deltaX = Interlocked.Exchange(ref _pendingDeltaX, 0);
            var deltaY = Interlocked.Exchange(ref _pendingDeltaY, 0);
            if (deltaX == 0 && deltaY == 0)
            {
                continue;
            }

            AppSettings snapshot;
            lock (_settingsLock)
            {
                snapshot = _settings.Clone();
            }

            if (Math.Abs(deltaX) > Math.Abs(deltaY))
            {
                _verticalConverter.Reset();
                _horizontalConverter.ProcessHorizontalMovement(
                    ClampToInt(deltaX),
                    snapshot.Sensitivity,
                    snapshot.Threshold,
                    snapshot.ReverseHorizontal,
                    NativeMethods.TrySendHorizontalWheel,
                    MaxWheelStepsPerTick);
            }
            else
            {
                _horizontalConverter.Reset();
                _verticalConverter.ProcessVerticalMovement(
                    ClampToInt(deltaY),
                    snapshot.Sensitivity,
                    snapshot.Threshold,
                    snapshot.ReverseVertical,
                    NativeMethods.TrySendVerticalWheel,
                    MaxWheelStepsPerTick);
            }
        }
    }

    private static int ClampToInt(long value)
    {
        return value switch
        {
            > int.MaxValue => int.MaxValue,
            < int.MinValue => int.MinValue,
            _ => (int)value
        };
    }
}
