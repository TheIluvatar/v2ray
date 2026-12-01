using ServiceLib.Handler.SysProxy;
using v2rayN.Manager;
using v2rayN.Views;

namespace v2rayN;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App
{
    public static EventWaitHandle ProgramStarted;

    public App()
    {
        DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
    }

    /// <summary>
    /// Open only one process
    /// </summary>
    /// <param name="e"></param>
    protected override void OnStartup(StartupEventArgs e)
    {
        // English only: every string in this build is English, whatever the Windows display language.
        var en = new CultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentUICulture = en;
        Thread.CurrentThread.CurrentUICulture = en;

        var exePathKey = Utils.GetMd5(Utils.GetExePath());

        var rebootas = e.Args.Any(t => t == Global.RebootAs);
        ProgramStarted = new EventWaitHandle(false, EventResetMode.AutoReset, exePathKey, out var bCreatedNew);
        if (!rebootas && !bCreatedNew)
        {
            ProgramStarted.Set();
            Environment.Exit(0);
            return;
        }

        if (!AppManager.Instance.InitApp())
        {
            UI.Show("Couldn't load the settings file. Please restart the app.");
            Environment.Exit(0);
            return;
        }

        AppManager.Instance.WindowDialog = new WindowDialog();

        AppManager.Instance.InitComponents();

        RxAppBuilder.CreateReactiveUIBuilder()
            .WithWpf()
            .BuildApp();

        base.OnStartup(e);
        ThemeManager.Init();

        // Tun is automatic: whenever we're connected, every app goes through it (the app runs elevated).
        var cfg = ConfigState.Instance.Current;
        if (cfg != null && Utils.IsAdministrator() && !cfg.TunModeItem.EnableTun)
        {
            cfg.TunModeItem.EnableTun = true;
        }

        var mainWindowViewModel = new MainWindowViewModel();
        var viewFor = SimpleViewLocator.Instance.ResolveView(mainWindowViewModel);
        viewFor!.ViewModel = mainWindowViewModel;

        var mainWindow = (MainWindow)viewFor;
        mainWindow.Show();
        MainWindow = mainWindow;

        var snap = Array.IndexOf(e.Args, "--ui-snapshots");
        if (snap >= 0 && snap + 1 < e.Args.Length)
        {
            var dir = e.Args[snap + 1];
            mainWindow.Dispatcher.InvokeAsync(async () =>
            {
                await UiSnapshot.RunAsync(dir, mainWindow);
                Environment.Exit(0);
            });
        }
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logging.SaveLog("App_DispatcherUnhandledException", e.Exception);
        e.Handled = true;
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject != null)
        {
            Logging.SaveLog("CurrentDomain_UnhandledException", (Exception)e.ExceptionObject);
        }
    }

    private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Logging.SaveLog("TaskScheduler_UnobservedTaskException", e.Exception);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Logging.SaveLog("OnExit");
        // Last line of defence: never leave Windows pointing at a proxy that is about to die.
        SysProxySnapshot.Restore();
        KillSwitchHandler.ReleaseAsync().GetAwaiter().GetResult();
        base.OnExit(e);
        Process.GetCurrentProcess().Kill();
    }
}
