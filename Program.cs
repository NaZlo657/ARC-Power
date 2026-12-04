namespace ArcPower;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        using var mutex = new Mutex(true, "ArcPower.SingleInstance", out bool created);
        if (!created) return;
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Log.Error("ui-thread", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception ex) Log.Error("fatal", ex); };
        TaskScheduler.UnobservedTaskException += (_, e) => { Log.Error("task", e.Exception); e.SetObserved(); };
        ApplicationConfiguration.Initialize();
        // --tray: стартовать свёрнутым в трей (для автозапуска)
        Application.Run(new TrayApp(!args.Contains("--tray")));
    }
}
