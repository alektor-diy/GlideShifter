using Microsoft.Win32;

namespace GlideShifter.Services;

internal sealed class StartupService(LogService log)
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "GlideShifter";
    private readonly LogService _log = log;

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(ValueName) is string value && !string.IsNullOrWhiteSpace(value);
    }

    public void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
            ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

        if (enabled)
        {
            var executablePath = Environment.ProcessPath ?? Application.ExecutablePath;
            key.SetValue(ValueName, QuotePath(executablePath), RegistryValueKind.String);
            _log.Info("Startup registration enabled.");
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            _log.Info("Startup registration disabled.");
        }
    }

    private static string QuotePath(string path)
    {
        return $"\"{path}\"";
    }
}
