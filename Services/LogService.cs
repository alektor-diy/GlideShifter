using System.Text;

namespace GlideShifter.Services;

internal sealed class LogService : IDisposable
{
    private const long MaxLogBytes = 512 * 1024;
    private readonly object _sync = new();
    private readonly string _logPath;

    public LogService()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GlideShifter",
            "logs");
        Directory.CreateDirectory(directory);
        _logPath = Path.Combine(directory, "GlideShifter.log");
        RotateIfNeeded();
    }

    public void Info(string message)
    {
        Write("INFO", message);
    }

    public void Error(string message, Exception? exception = null)
    {
        var text = exception is null ? message : $"{message} {exception.GetType().Name}: {exception.Message}";
        Write("ERROR", text);
    }

    public void Dispose()
    {
    }

    private void Write(string level, string message)
    {
        try
        {
            lock (_sync)
            {
                RotateIfNeeded();
                var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] {message}{Environment.NewLine}";
                File.AppendAllText(_logPath, line, new UTF8Encoding(false));
            }
        }
        catch
        {
            // Logging must never break input handling or application shutdown.
        }
    }

    private void RotateIfNeeded()
    {
        if (!File.Exists(_logPath))
        {
            return;
        }

        var file = new FileInfo(_logPath);
        if (file.Length < MaxLogBytes)
        {
            return;
        }

        var rotatedPath = Path.ChangeExtension(_logPath, ".1.log");
        if (File.Exists(rotatedPath))
        {
            File.Delete(rotatedPath);
        }

        File.Move(_logPath, rotatedPath);
    }
}
