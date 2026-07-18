namespace GlideShifter.Models;

internal sealed class AppSettings
{
    public int ScrollKey { get; set; } = 126;
    public string ScrollKeyName { get; set; } = "F15";
    public double Sensitivity { get; set; } = 1.0;
    public double Threshold { get; set; } = 8.0;
    public bool ReverseVertical { get; set; }
    public bool ReverseHorizontal { get; set; }
    public bool StartWithWindows { get; set; }

    public AppSettings Clone()
    {
        return new AppSettings
        {
            ScrollKey = ScrollKey,
            ScrollKeyName = ScrollKeyName,
            Sensitivity = Sensitivity,
            Threshold = Threshold,
            ReverseVertical = ReverseVertical,
            ReverseHorizontal = ReverseHorizontal,
            StartWithWindows = StartWithWindows
        };
    }

    public void Normalize()
    {
        if (ScrollKey <= 0)
        {
            ScrollKey = 126;
            ScrollKeyName = "F15";
        }

        if (string.IsNullOrWhiteSpace(ScrollKeyName))
        {
            ScrollKeyName = KeyName.FromVirtualKey(ScrollKey);
        }

        Sensitivity = Math.Clamp(Sensitivity, 0.1, 20.0);
        Threshold = Math.Clamp(Threshold, 1.0, 200.0);
    }
}

internal static class KeyName
{
    public static string FromVirtualKey(int virtualKeyCode)
    {
        return virtualKeyCode switch
        {
            >= 0x70 and <= 0x87 => $"F{virtualKeyCode - 0x6F}",
            0x10 => "Shift",
            0x11 => "Ctrl",
            0x12 => "Alt",
            0x08 => "Backspace",
            0x09 => "Tab",
            0x0D => "Enter",
            0x13 => "Pause",
            0x14 => "Caps Lock",
            0x1B => "Esc",
            0x20 => "Space",
            0x21 => "Page Up",
            0x22 => "Page Down",
            0x23 => "End",
            0x24 => "Home",
            0x25 => "Left",
            0x26 => "Up",
            0x27 => "Right",
            0x28 => "Down",
            0x2C => "Print Screen",
            0x2D => "Insert",
            0x2E => "Delete",
            0x5B => "Left Windows",
            0x5C => "Right Windows",
            0x5D => "Application",
            0xBA => ";",
            0xBB => "=",
            0xBC => ",",
            0xBD => "-",
            0xBE => ".",
            0xBF => "/",
            0xC0 => "`",
            0x90 => "Num Lock",
            0x91 => "Scroll Lock",
            0xA0 => "Left Shift",
            0xA1 => "Right Shift",
            0xA2 => "Left Ctrl",
            0xA3 => "Right Ctrl",
            0xA4 => "Left Alt",
            0xA5 => "Right Alt",
            0xDB => "[",
            0xDC => "\\",
            0xDD => "]",
            0xDE => "'",
            >= 0x30 and <= 0x5A => ((char)virtualKeyCode).ToString(),
            _ => $"VK 0x{virtualKeyCode:X2}"
        };
    }
}

internal static class ScrollKeyPolicy
{
    private static readonly HashSet<int> ProhibitedKeys =
    [
        0x10, // Shift
        0x11, // Ctrl
        0x12, // Alt
        0x1B, // Esc
        0x5B, // Left Windows
        0x5C, // Right Windows
        0xA0, // Left Shift
        0xA1, // Right Shift
        0xA2, // Left Ctrl
        0xA3, // Right Ctrl
        0xA4, // Left Alt
        0xA5 // Right Alt
    ];

    private static readonly HashSet<int> CautionKeys =
    [
        0x08, // Backspace
        0x09, // Tab
        0x0D, // Enter
        0x13, // Pause
        0x14, // Caps Lock
        0x20, // Space
        0x25, // Left
        0x26, // Up
        0x27, // Right
        0x28, // Down
        0x2C, // Print Screen
        0x2E, // Delete
        0x90, // Num Lock
        0x91 // Scroll Lock
    ];

    public static bool IsProhibited(int virtualKeyCode)
    {
        return ProhibitedKeys.Contains(virtualKeyCode);
    }

    public static bool NeedsCaution(int virtualKeyCode)
    {
        return CautionKeys.Contains(virtualKeyCode) || IsTypingKey(virtualKeyCode);
    }

    private static bool IsTypingKey(int virtualKeyCode)
    {
        return virtualKeyCode is
            >= 0x30 and <= 0x5A // 0-9, A-Z
            or >= 0xBA and <= 0xC0 // OEM punctuation
            or >= 0xDB and <= 0xDE; // OEM punctuation
    }
}
