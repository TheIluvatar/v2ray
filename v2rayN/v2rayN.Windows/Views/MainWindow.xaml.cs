using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using v2rayN.Base;
using v2rayN.Manager;

namespace v2rayN.Views;

public partial class MainWindow
{
    private static Config _config;
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(3) };

    public MainWindow()
    {
        InitializeComponent();

        _config = ConfigTextHandler.Config;
        ThreadPool.RegisterWaitForSingleObject(App.ProgramStarted, OnProgramStarted, null, -1, false);

        App.Current.SessionEnding += Current_SessionEnding;
        Closing += MainWindow_Closing;
        PreviewKeyDown += MainWindow_PreviewKeyDown;

        // Toolbar flyouts open below their buttons.
        btnConfigs.Click += (_, _) => OpenFlyout(btnConfigs);
        btnSettings.Click += (_, _) => OpenFlyout(btnSettings);
        btnNewUpdate.Click += async (_, _) => await UpdateEnginesAsync();
        menuUpdateEngines.Click += async (_, _) => await UpdateEnginesAsync();

        InitThemeFlyout();

        togLogPanel.Checked += (_, _) => SetLogPanelExpanded(true);
        togLogPanel.Unchecked += (_, _) => SetLogPanelExpanded(false);
        tabLog.Click += (_, _) =>
        {
            tabLog.IsChecked = false;
            togLogPanel.IsChecked = togLogPanel.IsChecked != true;
        };
        SetLogPanelExpanded(false);

        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            toast.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
        };

        this.WhenActivated(disposables =>
        {
            // Import
            this.BindCommand(ViewModel, vm => vm.AddServerViaClipboardCmd, v => v.menuAddServerViaClipboard).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddServerViaScanCmd, v => v.menuAddServerViaScan).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddVlessServerCmd, v => v.menuAddVlessServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddVmessServerCmd, v => v.menuAddVmessServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddTrojanServerCmd, v => v.menuAddTrojanServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddShadowsocksServerCmd, v => v.menuAddShadowsocksServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddHysteria2ServerCmd, v => v.menuAddHysteria2Server).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddTuicServerCmd, v => v.menuAddTuicServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddWireguardServerCmd, v => v.menuAddWireguardServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddAnytlsServerCmd, v => v.menuAddAnytlsServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddSocksServerCmd, v => v.menuAddSocksServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddHttpServerCmd, v => v.menuAddHttpServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddCustomServerCmd, v => v.menuAddCustomServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddPolicyGroupServerCmd, v => v.menuAddPolicyGroupServer).DisposeWith(disposables);

            // Subscriptions
            this.BindCommand(ViewModel, vm => vm.SubSettingCmd, v => v.menuSubSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateCmd, v => v.menuSubUpdate).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateViaProxyCmd, v => v.menuSubUpdateViaProxy).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubGroupUpdateCmd, v => v.menuSubGroupUpdate).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubGroupUpdateViaProxyCmd, v => v.menuSubGroupUpdateViaProxy).DisposeWith(disposables);

            // Settings
            this.BindCommand(ViewModel, vm => vm.OptionSettingCmd, v => v.menuOptionSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RoutingSettingCmd, v => v.menuRoutingSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.DNSSettingCmd, v => v.menuDNSSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GlobalHotkeySettingCmd, v => v.menuGlobalHotkeySetting).DisposeWith(disposables);

            // Connect / Restart
            this.BindCommand(ViewModel, vm => vm.ConnectCmd, v => v.btnConnect).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ReloadCmd, v => v.btnRestart).DisposeWith(disposables);
            this.WhenAnyValue(v => v.ViewModel.ConnectionState)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(ApplyConnectionState)
                .DisposeWith(disposables);

            this.WhenAnyValue(v => v.ViewModel.BlNewUpdate)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(b => btnNewUpdate.Visibility = b ? Visibility.Visible : Visibility.Collapsed)
                .DisposeWith(disposables);

            this.WhenAnyValue(v => v.ViewModel.ProfilesViewModel)
                .Subscribe(vm => ViewHost.Show(tabProfiles, vm))
                .DisposeWith(disposables);
            this.WhenAnyValue(v => v.ViewModel.MsgViewModel)
                .Subscribe(vm => ViewHost.Show(tabMsgView, vm))
                .DisposeWith(disposables);
            this.WhenAnyValue(v => v.ViewModel.StatusBarViewModel)
                .Subscribe(vm => ViewHost.Show(contentStatusBarView, vm))
                .DisposeWith(disposables);

            ViewModel.ReadTextFromClipboardInteraction.RegisterHandler(interaction =>
            {
                interaction.SetOutput(WindowsUtils.GetClipboardData());
            }).DisposeWith(disposables);

            ViewModel.ScanCameraInteraction.RegisterHandler(interaction =>
            {
                var win = new CameraScanWindow { Owner = this };
                win.ShowDialog();
                if (win.UseScreen)
                {
                    ShowHideWindow(false);
                    var bytes = QRCodeWindowsUtils.CaptureScreen(this);
                    ShowHideWindow(true);
                    interaction.SetOutput(bytes == null ? null : QRCodeUtils.ParseBarcode(bytes));
                    return;
                }
                interaction.SetOutput(win.Result);
            }).DisposeWith(disposables);

            ViewModel.ScanScreenInteraction.RegisterHandler(interaction =>
            {
                ShowHideWindow(false);
                if (Application.Current?.MainWindow is { } window)
                {
                    interaction.SetOutput(QRCodeWindowsUtils.CaptureScreen(window));
                }
                ShowHideWindow(true);
            }).DisposeWith(disposables);

            ViewModel.BrowseImageFileInteraction.RegisterHandler(interaction =>
            {
                interaction.SetOutput(UI.OpenFileDialog(out var fileName, "PNG|*.png|All|*.*") == true ? fileName : null);
            }).DisposeWith(disposables);

            ViewModel.ShowHideWindowInteraction.RegisterHandler(interaction =>
            {
                ShowHideWindow(interaction.Input);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            AppEvents.SendSnackMsgRequested
                .AsObservable()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(ShowToast)
                .DisposeWith(disposables);

            AppEvents.AppExitRequested
                .AsObservable()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(_ => StorageUI())
                .DisposeWith(disposables);

            AppEvents.ShutdownRequested
                .AsObservable()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(_ => Application.Current.Shutdown())
                .DisposeWith(disposables);
        });

        Title = "V2Ray";
        if (_config.UiItem.AutoHideStartup)
        {
            WindowState = WindowState.Minimized;
        }
        if (!_config.GuiItem.EnableHWA)
        {
            RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        }

        WindowsManager.Instance.RegisterGlobalHotkey(_config, OnHotkeyHandler, null);
    }

    #region Toolbar

    private static void OpenFlyout(Button button)
    {
        if (button.ContextMenu is not { } menu)
        {
            return;
        }
        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Bottom;
        menu.HorizontalOffset = -12;
        menu.VerticalOffset = -2;
        menu.IsOpen = true;
    }

    private void InitThemeFlyout()
    {
        btnTheme.Checked += (_, _) => popTheme.IsOpen = true;
        popTheme.Closed += (_, _) => btnTheme.IsChecked = false;

        var theme = ThemeManager.CurrentTheme;
        rbThemeSystem.IsChecked = theme is not (nameof(ETheme.Light) or nameof(ETheme.Dark));
        rbThemeLight.IsChecked = theme == nameof(ETheme.Light);
        rbThemeDark.IsChecked = theme == nameof(ETheme.Dark);
        rbThemeSystem.Checked += async (_, _) => await ThemeManager.SetThemeAsync(nameof(ETheme.FollowSystem));
        rbThemeLight.Checked += async (_, _) => await ThemeManager.SetThemeAsync(nameof(ETheme.Light));
        rbThemeDark.Checked += async (_, _) => await ThemeManager.SetThemeAsync(nameof(ETheme.Dark));

        var sizes = new[] { 12, 13, 14, 15, 16, 18 };
        cmbFontSize.ItemsSource = sizes.Select(s => s == ThemeManager.DefaultFontSize ? $"Default ({s})" : s.ToString()).ToList();
        cmbFontSize.SelectedIndex = Array.IndexOf(sizes, ThemeManager.CurrentFontSize) is var i and >= 0 ? i : 2;
        cmbFontSize.SelectionChanged += async (_, _) =>
        {
            if (cmbFontSize.SelectedIndex >= 0)
            {
                await ThemeManager.SetFontSizeAsync(sizes[cmbFontSize.SelectedIndex]);
            }
        };
    }

    /// <summary>One click, no dialog: update Xray, sing-box and geo/rule files.</summary>
    private async Task UpdateEnginesAsync()
    {
        if (ViewModel?.CheckUpdateViewModel is not { } vm || vm.IsUpdating)
        {
            return;
        }
        btnNewUpdate.IsEnabled = false;
        menuUpdateEngines.IsEnabled = false;
        txtNewUpdate.Text = "Updating…";
        btnNewUpdate.Visibility = Visibility.Visible;
        try
        {
            await vm.UpdateAllSilentlyAsync();
        }
        finally
        {
            txtNewUpdate.Text = "Update";
            btnNewUpdate.IsEnabled = true;
            menuUpdateEngines.IsEnabled = true;
            btnNewUpdate.Visibility = ViewModel.BlNewUpdate ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    #endregion Toolbar

    #region Event

    private void OnProgramStarted(object state, bool timeout)
    {
        Application.Current?.Dispatcher.Invoke(() => ShowHideWindow(true));
    }

    private void ShowToast(string content)
    {
        if (content.IsNullOrEmpty())
        {
            return;
        }
        txtToast.Text = content;
        toast.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(150)));
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void OnHotkeyHandler(EGlobalHotkey e)
    {
        switch (e)
        {
            case EGlobalHotkey.ShowForm:
                ShowHideWindow(null);
                break;

            // Remapped in this build: the second hotkey toggles the connection.
            case EGlobalHotkey.SystemProxyClear:
            case EGlobalHotkey.SystemProxySet:
            case EGlobalHotkey.SystemProxyUnchanged:
            case EGlobalHotkey.SystemProxyPac:
                ViewModel?.ConnectCmd.Execute().Subscribe();
                break;
        }
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        ShowHideWindow(false);
    }

    private async void Current_SessionEnding(object sender, SessionEndingCancelEventArgs e)
    {
        Logging.SaveLog("Current_SessionEnding");
        StorageUI();
        await AppManager.Instance.AppExitAsync(false);
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.V)
        {
            if (Keyboard.FocusedElement is TextBox)
            {
                return;
            }
            var clipboardData = WindowsUtils.GetClipboardData();
            if (clipboardData.IsNotEmpty() && ViewModel != null)
            {
                _ = ViewModel.AddServerViaClipboardAsync(clipboardData);
            }
        }
    }

    #endregion Event

    #region UI

    public void ShowHideWindow(bool? blShow)
    {
        var bl = blShow ?? !AppManager.Instance.ShowInTaskbar;
        if (bl)
        {
            Show();
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            Activate();
            Focus();
        }
        else
        {
            Hide();
        }
        AppManager.Instance.ShowInTaskbar = bl;
    }

    protected override void OnLoaded(object? sender, RoutedEventArgs e)
    {
        base.OnLoaded(sender, e);
        if (_config.UiItem.AutoHideStartup)
        {
            ShowHideWindow(false);
        }
    }

    private void StorageUI()
    {
        ConfigTextHandler.SaveWindowSizeItem(GetType().Name, Width, Height);
    }

    private void SetLogPanelExpanded(bool expanded)
    {
        rowLog.Height = expanded ? new GridLength(220) : GridLength.Auto;
        divLog.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        tabMsgView.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        iconLogPanel.Icon = expanded ? "chevron-down" : "chevron-up";
    }

    private void ApplyConnectionState(EConnectionState state)
    {
        btnConnect.ClearValue(BackgroundProperty);
        btnConnect.ClearValue(ForegroundProperty);
        btnConnect.ClearValue(BorderBrushProperty);
        btnConnect.ClearValue(BorderThicknessProperty);
        SetSpinning(false);

        switch (state)
        {
            case EConnectionState.Connecting:
                iconConnect.Icon = "loader-circle";
                txtConnect.Text = "Connecting…";
                btnConnect.SetResourceReference(BackgroundProperty, "AccentHoverBrush");
                SetSpinning(true);
                break;

            case EConnectionState.Connected:
                // Outlined: bg/layer, 1.5 border/accent, accent text.
                iconConnect.Icon = "power";
                txtConnect.Text = "Disconnect";
                btnConnect.SetResourceReference(BackgroundProperty, "LayerBrush");
                btnConnect.SetResourceReference(ForegroundProperty, "TextAccentBrush");
                btnConnect.SetResourceReference(BorderBrushProperty, "BorderAccentBrush");
                btnConnect.BorderThickness = new Thickness(1.5);
                break;

            case EConnectionState.Failed:
                iconConnect.Icon = "rotate-ccw";
                txtConnect.Text = "Try again";
                btnConnect.SetResourceReference(BackgroundProperty, "StatusDangerBrush");
                break;

            default:
                iconConnect.Icon = "power";
                txtConnect.Text = "Connect";
                break;
        }
        System.Windows.Automation.AutomationProperties.SetName(btnConnect, txtConnect.Text);
        btnRestart.Visibility = state == EConnectionState.Connected ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SetSpinning(bool on)
    {
        var glyph = iconConnect.Glyph;
        if (on)
        {
            glyph.RenderTransform = new RotateTransform();
            var anim = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) { RepeatBehavior = RepeatBehavior.Forever };
            glyph.RenderTransform.BeginAnimation(RotateTransform.AngleProperty, anim);
        }
        else
        {
            glyph.RenderTransform = null;
        }
    }

    #endregion UI
}
