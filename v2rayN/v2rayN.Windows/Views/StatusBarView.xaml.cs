using v2rayN.Manager;

namespace v2rayN.Views;

public partial class StatusBarView
{
    private static Config _config;

    public StatusBarView()
    {
        InitializeComponent();
        popAppRouting.Opened += (_, _) =>
        {
            ViewModel?.LoadAppEntries();
            var mode = ViewModel?.AppRoutingMode ?? 0;
            rbAllApps.IsChecked = mode == 0;
            rbOnlySelected.IsChecked = mode == 1;
            rbAllExcept.IsChecked = mode == 2;
        };
        popAppRouting.Closed += async (_, _) =>
        {
            if (ViewModel == null)
            {
                return;
            }
            ViewModel.AppRoutingMode = rbOnlySelected.IsChecked == true ? 1 : rbAllExcept.IsChecked == true ? 2 : 0;
            await ViewModel.ApplyAppRoutingAsync();
        };
        btnAddApp.Click += (_, _) =>
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Apps (*.exe)|*.exe", Title = "Choose an app" };
            // Keep the flyout open while the file picker is up.
            popAppRouting.StaysOpen = true;
            if (dlg.ShowDialog() == true)
            {
                ViewModel?.AddApp(dlg.FileName);
            }
            popAppRouting.StaysOpen = false;
        };
        _config = ConfigTextHandler.Config;

        menuExit.Click += menuExit_Click;
        txtConnectionInfo.PreviewMouseDown += txtRunningInfoDisplay_MouseDoubleClick;

        this.WhenActivated(disposables =>
        {



            this.OneWayBind(ViewModel, vm => vm.RunningServerToolTipText, v => v.tbNotify.ToolTipText).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.NotifyLeftClickCmd, v => v.tbNotify.LeftClickCommand).DisposeWith(disposables);

            //status bar
            this.BindCommand(ViewModel, vm => vm.ShowWindowCmd, v => v.menuOpenApp).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.KillSwitchOn, v => v.togKillSwitch.IsChecked).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.AppRoutingLabel, v => v.txtAppRouting.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AppSearchText, v => v.txtAppSearch.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.VisibleAppEntries, v => v.lstApps.ItemsSource).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ConnectToggleCmd, v => v.menuConnectToggle).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ConnectMenuHeader, v => v.menuConnectToggle.Header).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ConnectionInfoDisplay, v => v.txtConnectionInfo.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.WarningDisplay, v => v.txtWarning.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.WarningDisplay, v => v.txtWarning.ToolTip).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.BlHasWarning, v => v.spWarning.Visibility).DisposeWith(disposables);


            ViewModel.SetClipboardDataInteraction.RegisterHandler(interaction =>
            {
                var strData = interaction.Input;
                WindowsUtils.SetClipboardData(strData);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.DispatcherRefreshIconInteraction.RegisterHandler(interaction =>
            {
                Application.Current?.Dispatcher.Invoke(async () => await RefreshIcon(), DispatcherPriority.Normal);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);
        });

        _ = RefreshIcon();
    }

    private async Task RefreshIcon()
    {
        tbNotify.Icon = await WindowsManager.Instance.GetNotifyIcon(_config);
        Application.Current.MainWindow?.Icon = WindowsManager.Instance.GetAppIcon(_config);
    }

    private async void menuExit_Click(object sender, RoutedEventArgs e)
    {
        tbNotify.Dispose();
        await AppManager.Instance.AppExitAsync(true);
    }

    private void txtRunningInfoDisplay_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        ViewModel?.TestServerAvailability();
    }
}
