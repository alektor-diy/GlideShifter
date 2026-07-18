using System.Runtime.InteropServices;

namespace GlideShifter.Hooks;

internal sealed class MouseHook : IDisposable
{
    private readonly NativeMethods.HookProc _proc;
    private readonly object _anchorLock = new();
    private nint _hookHandle;
    private NativeMethods.POINT? _lastPoint;
    private NativeMethods.POINT? _anchorPoint;
    private bool _disposed;

    public MouseHook()
    {
        _proc = HookCallback;
    }

    public event Func<MouseHookEventArgs, bool>? MouseMove;

    public void Install()
    {
        if (_hookHandle != nint.Zero)
        {
            return;
        }

        _hookHandle = NativeMethods.SetWindowsHookExW(
            NativeMethods.WH_MOUSE_LL,
            _proc,
            NativeMethods.GetCurrentModuleHandle(),
            0);

        if (_hookHandle == nint.Zero)
        {
            throw new InvalidOperationException("Mouse hook could not be installed.");
        }
    }

    public void ResetBaseline()
    {
        _lastPoint = null;
    }

    public void LockCursorAtCurrentPosition()
    {
        if (!NativeMethods.GetCursorPos(out var point))
        {
            return;
        }

        lock (_anchorLock)
        {
            _anchorPoint = point;
            _lastPoint = null;
        }
    }

    public void UnlockCursor()
    {
        lock (_anchorLock)
        {
            _anchorPoint = null;
            _lastPoint = null;
        }
    }

    public void EnforceCursorLock()
    {
        NativeMethods.POINT? anchor;
        lock (_anchorLock)
        {
            anchor = _anchorPoint;
        }

        if (anchor is null)
        {
            return;
        }

        if (!NativeMethods.GetCursorPos(out var current))
        {
            return;
        }

        if (current.x != anchor.Value.x || current.y != anchor.Value.y)
        {
            NativeMethods.SetCursorPos(anchor.Value.x, anchor.Value.y);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_hookHandle != nint.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookHandle);
            _hookHandle = nint.Zero;
        }
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode < 0 || wParam.ToInt32() != NativeMethods.WM_MOUSEMOVE)
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        try
        {
            var data = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
            if (IsInjected(data.flags))
            {
                return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
            }

            NativeMethods.POINT? anchor;
            lock (_anchorLock)
            {
                anchor = _anchorPoint;
            }

            if (anchor is not null)
            {
                var anchoredDeltaX = data.pt.x - anchor.Value.x;
                var anchoredDeltaY = data.pt.y - anchor.Value.y;
                if (anchoredDeltaX != 0 || anchoredDeltaY != 0)
                {
                    NativeMethods.SetCursorPos(anchor.Value.x, anchor.Value.y);
                }

                var suppressAnchoredMove = MouseMove?.Invoke(new MouseHookEventArgs(anchoredDeltaX, anchoredDeltaY)) == true;
                return suppressAnchoredMove ? 1 : NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
            }

            if (_lastPoint is null)
            {
                _lastPoint = data.pt;
                return MouseMove?.Invoke(new MouseHookEventArgs(0, 0)) == true
                    ? 1
                    : NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
            }

            var deltaX = data.pt.x - _lastPoint.Value.x;
            var deltaY = data.pt.y - _lastPoint.Value.y;
            _lastPoint = data.pt;

            var suppress = MouseMove?.Invoke(new MouseHookEventArgs(deltaX, deltaY)) == true;
            return suppress ? 1 : NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }
        catch
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }
    }

    private static bool IsInjected(int flags)
    {
        const int injectedMask = NativeMethods.LLMHF_INJECTED | NativeMethods.LLMHF_LOWER_IL_INJECTED;
        return (flags & injectedMask) != 0;
    }
}

internal sealed class MouseHookEventArgs(int deltaX, int deltaY)
{
    public int DeltaX { get; } = deltaX;
    public int DeltaY { get; } = deltaY;
}
