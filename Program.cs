using GlideShifter.Services;

namespace GlideShifter;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var log = new LogService();
        Application.ThreadException += (_, e) => log.Error("UI thread exception.", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
            {
                log.Error("Unhandled exception.", exception);
            }
        };

        using var singleInstance = new SingleInstanceService(log);
        if (!singleInstance.TryStart())
        {
            singleInstance.SignalExistingInstance();
            return;
        }

        log.Info("Application started.");
        using var context = new AppContext(log, singleInstance);
        Application.Run(context);
        log.Info("Application exited.");
    }
}
