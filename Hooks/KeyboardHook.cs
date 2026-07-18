using System.Runtime.InteropServices;

namespace GlideShifter.Hooks;

internal sealed class KeyboardHook : IDisposable
{
    private readonly NativeMethods.HookProc _proc;
    private nint _hookHandle;
    private bool _disposed;

    public KeyboardHook()
    {
        _proc = HookCallback;
    }

    public event Func<KeyboardHookEventArgs, bool>? KeyEvent;

    public void Install()
    {
        if (_hookHandle != nint.Zero)
        {
            return;
        }

        _hookHandle = NativeMethods.SetWindowsHookExW(
            NativeMethods.WH_KEYBOARD_LL,
            _proc,
            NativeMethods.GetCurrentModuleHandle(),
            0);

        if (_hookHandle == nint.Zero)
        {
            throw new InvalidOperationException("Keyboard hook could not be installed.");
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
        if (nCode < 0)
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        var message = wParam.ToInt32();
        var isDown = message is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN;
        var isUp = message is NativeMethods.WM_KEYUP or NativeMethods.WM_SYSKEYUP;
        if (!isDown && !isUp)
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        try
        {
            var data = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
            var args = new KeyboardHookEventArgs(data.vkCode, isDown, data.flags);
            var suppress = KeyEvent?.Invoke(args) == true;
            return suppress ? 1 : NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }
        catch
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }
    }
}

internal sealed class KeyboardHookEventArgs(int virtualKeyCode, bool isKeyDown, int flags)
{
    public int VirtualKeyCode { get; } = virtualKeyCode;
    public bool IsKeyDown { get; } = isKeyDown;
    public int Flags { get; } = flags;
    public bool IsInjected { get; } =
        (flags & (NativeMethods.LLKHF_INJECTED | NativeMethods.LLKHF_LOWER_IL_INJECTED)) != 0;
}
