using System.Windows.Controls;
using v2rayN.Manager;

namespace v2rayN.Views;

public partial class OptionSettingWindow
{
    private static readonly int[] _updateHours = [0, 6, 12, 24, 48, 168];
    private static readonly int[] _fontSizes = [12, 13, 14, 15, 16, 18];
    private static readonly string[] _themes = [nameof(ETheme.FollowSystem), nameof(ETheme.Light), nameof(ETheme.Dark)];

    public OptionSettingWindow()
    {
        InitializeComponent();
        var config = ConfigTextHandler.Config;

        cmbloglevel.ItemsSource = Global.LogLevels;
        cmbdefFingerprint.ItemsSource = Global.Fingerprints;
        cmbMtu.ItemsSource = Global.TunMtus;
        cmbStack.ItemsSource = Global.TunStacks;
        foreach (var cmb in new[] { cmbCoreType1, cmbCoreType3, cmbCoreType4, cmbCoreType5, cmbCoreType6, cmbCoreType7, cmbCoreType9 })
        {
            cmb.ItemsSource = Global.CoreTypes;
        }
        cmbMixedConcurrencyCount.ItemsSource = Enumerable.Range(Global.SpeedTestConcurrencyCountMin, 20).ToList();
        cmbSpeedTestTimeout.ItemsSource = Enumerable.Range(2, 5).Select(i => i * 5).ToList();
        cmbSpeedPingTestUrl.ItemsSource = Global.SpeedPingTestUrls;
        cmbGetFilesSourceUrl.ItemsSource = Global.GeoFilesSources;
        cmbAutoUpdateInterval.ItemsSource = _updateHours.Select(h => h switch
        {
            0 => "Never",
            168 => "Every week",
            24 => "Every day",
            48 => "Every 2 days",
            _ => $"Every {h} hours",
        }).ToList();
        cmbTheme.ItemsSource = new[] { "Use system setting", "Light", "Dark" };
        cmbTheme.SelectedIndex = Math.Max(0, Array.IndexOf(_themes, ThemeManager.CurrentTheme));
        cmbFontSize.ItemsSource = _fontSizes.Select(s => s == ThemeManager.DefaultFontSize ? $"Default ({s})" : s.ToString()).ToList();
        cmbFontSize.SelectedIndex = Math.Max(0, Array.IndexOf(_fontSizes, ThemeManager.CurrentFontSize));
        togKillSwitch.IsChecked = config.TunModeItem.KillSwitch;

        lstNav.SelectionChanged += (_, _) => ShowPage();
        lstNav.SelectedIndex = 0;

        this.WhenActivated(disposables =>
        {
            this.Bind(ViewModel, vm => vm.LocalPort, v => v.txtlocalPort.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.UdpEnabled, v => v.togudpEnabled.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SniffingEnabled, v => v.togsniffingEnabled.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AllowLANConn, v => v.togAllowLANConn.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.LogEnabled, v => v.toglogEnabled.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Loglevel, v => v.cmbloglevel.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.DefFingerprint, v => v.cmbdefFingerprint.Text).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.AutoRun, v => v.togAutoRun.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AutoHideStartup, v => v.togAutoHideStartup.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.DoubleClick2Activate, v => v.togDoubleClick2Activate.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableDragDropSort, v => v.togEnableDragDropSort.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.KeepOlderDedupl, v => v.togKeepOlderDedupl.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableHWA, v => v.togEnableHWA.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.GeoFileSourceUrl, v => v.cmbGetFilesSourceUrl.Text).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.SpeedTestTimeout, v => v.cmbSpeedTestTimeout.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SpeedPingTestUrl, v => v.cmbSpeedPingTestUrl.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.MixedConcurrencyCount, v => v.cmbMixedConcurrencyCount.Text).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.TunStrictRoute, v => v.togStrictRoute.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunStack, v => v.cmbStack.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunMtu, v => v.cmbMtu.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunEnableIPv6Address, v => v.togEnableIPv6Address.IsChecked).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.CoreType1, v => v.cmbCoreType1.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType3, v => v.cmbCoreType3.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType4, v => v.cmbCoreType4.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType5, v => v.cmbCoreType5.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType6, v => v.cmbCoreType6.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType7, v => v.cmbCoreType7.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType9, v => v.cmbCoreType9.Text).DisposeWith(disposables);

            var hours = ViewModel.AutoUpdateInterval;
            var idx = Array.IndexOf(_updateHours, hours);
            if (idx < 0)
            {
                idx = Array.FindIndex(_updateHours, h => h >= hours);
                idx = idx < 0 ? _updateHours.Length - 1 : idx;
            }
            cmbAutoUpdateInterval.SelectedIndex = idx;
            cmbAutoUpdateInterval.SelectionChanged += (_, _) =>
            {
                if (cmbAutoUpdateInterval.SelectedIndex >= 0)
                {
                    ViewModel.AutoUpdateInterval = _updateHours[cmbAutoUpdateInterval.SelectedIndex];
                }
            };

            this.BindCommand(ViewModel, vm => vm.SaveCmd, v => v.btnSave).DisposeWith(disposables);
        });

        // Settings that live outside the view model are applied with Save.
        btnSave.Click += async (_, _) => await ApplyLocalSettingsAsync();
    }

    private async Task ApplyLocalSettingsAsync()
    {
        var config = ConfigTextHandler.Config;
        config.TunModeItem.KillSwitch = togKillSwitch.IsChecked == true;
        if (cmbTheme.SelectedIndex >= 0)
        {
            config.UiItem.CurrentTheme = _themes[cmbTheme.SelectedIndex];
        }
        if (cmbFontSize.SelectedIndex >= 0)
        {
            config.UiItem.CurrentFontSize = _fontSizes[cmbFontSize.SelectedIndex];
        }
        ThemeManager.Apply();
        await ConfigTextHandler.SaveConfig();
    }

    private void ShowPage()
    {
        var pages = new StackPanel[] { pageGeneral, pageConnection, pageTun, pageEngines, pageUpdates, pageSpeed, pageAppearance };
        for (var i = 0; i < pages.Length; i++)
        {
            pages[i].Visibility = i == lstNav.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        }
        if (lstNav.SelectedItem is ListBoxItem { Tag: string title })
        {
            txtPageTitle.Text = title;
        }
        scroll.ScrollToTop();
    }
}
