namespace ServiceLib.ViewModels;

public partial class StatusBarViewModel : MyReactiveObject
{
    public Interaction<string, RxVoid> SetClipboardDataInteraction { get; } = new();
    public Interaction<RxVoid, string?> PasswordInputInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> DispatcherRefreshIconInteraction { get; } = new();
    public EventChannel<bool> SubscriptionsUpdateRequested { get; } = new();
    public EventChannel<bool?> ShowHideWindowRequested { get; } = new();

    private static readonly Lazy<StatusBarViewModel> _instance = new(() => new());
    public static StatusBarViewModel Instance => _instance.Value;

    public EventChannel<RxVoid> ReloadRequested { get; } = new();
    public EventChannel<RxVoid> AddServerViaScanRequested { get; } = new();
    public EventChannel<RxVoid> AddServerViaClipboardRequested { get; } = new();
    public EventChannel<RxVoid> ConnectToggleRequested { get; } = new();

    /// <summary>Tray menu: "Connect" or "Disconnect".</summary>
    [Reactive]
    public partial string ConnectMenuHeader { get; set; }

    public ReactiveCommand<RxVoid, RxVoid> ConnectToggleCmd { get; }

    #region ObservableCollection

    public BulkObservableCollection<RoutingItem> RoutingItems { get; } = [];

    [Reactive]
    public partial RoutingItem SelectedRouting { get; set; }

    #endregion ObservableCollection

    public ReactiveCommand<RxVoid, RxVoid> AddServerViaClipboardCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddServerViaScanCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SubUpdateCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SubUpdateViaProxyCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> CopyProxyCmdToClipboardCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> NotifyLeftClickCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> ShowWindowCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> HideWindowCmd { get; }

    #region System Proxy

    [Reactive]
    public partial bool BlSystemProxyClear { get; set; }

    [Reactive]
    public partial bool BlSystemProxySet { get; set; }

    [Reactive]
    public partial bool BlSystemProxyNothing { get; set; }

    [Reactive]
    public partial bool BlSystemProxyPac { get; set; }

    public ReactiveCommand<RxVoid, RxVoid> SystemProxyClearCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SystemProxySetCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SystemProxyNothingCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SystemProxyPacCmd { get; }

    [Reactive]
    public partial int SystemProxySelected { get; set; }

    [Reactive]
    public partial bool BlSystemProxyPacVisible { get; set; }

    #endregion System Proxy

    #region UI

    [Reactive]
    public partial string InboundDisplay { get; set; }

    [Reactive]
    public partial string InboundLanDisplay { get; set; }

    [Reactive]
    public partial string RunningServerDisplay { get; set; }

    [Reactive]
    public partial string RunningServerToolTipText { get; set; }

    [Reactive]
    public partial string RunningInfoDisplay { get; set; }

    [Reactive]
    public partial string SpeedProxyDisplay { get; set; }

    [Reactive]
    public partial string SpeedDirectDisplay { get; set; }

    [Reactive]
    public partial bool EnableTun { get; set; }

    [Reactive]
    public partial bool BlIsNonWindows { get; set; }

    #region Apps routing (footer flyout)

    /// <summary>0 all apps, 1 only selected apps, 2 all except selected.</summary>
    [Reactive]
    public partial int AppRoutingMode { get; set; }

    [Reactive]
    public partial string AppRoutingLabel { get; set; }

    [Reactive]
    public partial string AppSearchText { get; set; }

    public BulkObservableCollection<AppRoutingEntry> AppEntries { get; } = [];

    public List<AppRoutingEntry> VisibleAppEntries =>
        AppSearchText.IsNullOrEmpty()
            ? [.. AppEntries]
            : [.. AppEntries.Where(a => a.Title.Contains(AppSearchText, StringComparison.OrdinalIgnoreCase)
                                     || a.Name.Contains(AppSearchText, StringComparison.OrdinalIgnoreCase))];

    /// <summary>Fill the list: saved apps first, then apps that currently have a window open.</summary>
    public void LoadAppEntries()
    {
        var saved = new HashSet<string>(_config.TunModeItem.AppRoutingApps ?? [], StringComparer.OrdinalIgnoreCase);
        var entries = saved.Select(n => new AppRoutingEntry { Name = n, Title = TitleFor(n), IsSelected = true }).ToList();
        try
        {
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.MainWindowHandle == nint.Zero || p.Id == Environment.ProcessId)
                    {
                        continue;
                    }
                    var exe = p.ProcessName + (Utils.IsWindows() ? ".exe" : "");
                    if (entries.Any(e => e.Name.Equals(exe, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }
                    var title = p.MainModule?.FileVersionInfo.FileDescription;
                    entries.Add(new AppRoutingEntry { Name = exe, Title = title.IsNullOrEmpty() ? p.ProcessName : title!, IsSelected = false });
                }
                catch
                {
                    // access denied for some system processes
                }
                finally
                {
                    p.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog("AppsRouting", ex);
        }
        AppEntries.ReplaceRange([.. entries.OrderByDescending(e => e.IsSelected).ThenBy(e => e.Title)]);
        AppRoutingMode = _config.TunModeItem.AppRoutingMode;
        this.RaisePropertyChanged(nameof(VisibleAppEntries));
    }

    public void AddApp(string exePath)
    {
        var name = Path.GetFileName(exePath);
        if (name.IsNullOrEmpty())
        {
            return;
        }
        var existing = AppEntries.FirstOrDefault(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            existing.IsSelected = true;
        }
        else
        {
            string title;
            try { title = FileVersionInfo.GetVersionInfo(exePath).FileDescription ?? string.Empty; }
            catch { title = string.Empty; }
            AppEntries.Insert(0, new AppRoutingEntry { Name = name, Title = title.IsNullOrEmpty() ? Path.GetFileNameWithoutExtension(name) : title, IsSelected = true });
        }
        this.RaisePropertyChanged(nameof(VisibleAppEntries));
    }

    /// <summary>Save the flyout and, if connected, restart the core so the new rules apply.</summary>
    public async Task ApplyAppRoutingAsync()
    {
        _config.TunModeItem.AppRoutingMode = AppRoutingMode;
        _config.TunModeItem.AppRoutingApps = [.. AppEntries.Where(e => e.IsSelected).Select(e => e.Name)];
        await ConfigTextHandler.SaveConfig();
        UpdateAppRoutingLabel();
        if (SysProxyHandler.Engaged)
        {
            ReloadRequested.Publish();
        }
    }

    private void UpdateAppRoutingLabel()
    {
        var n = _config.TunModeItem.AppRoutingApps?.Count ?? 0;
        AppRoutingLabel = _config.TunModeItem.AppRoutingMode switch
        {
            AppRoutingRules.OnlySelected when n > 0 => $"Apps: {n} use VPN",
            AppRoutingRules.AllExceptSelected when n > 0 => $"Apps: {n} bypass VPN",
            _ => "Apps: all use VPN",
        };
    }

    private static string TitleFor(string exe) => Path.GetFileNameWithoutExtension(exe);

    #endregion Apps routing (footer flyout)

    /// <summary>Footer kill switch toggle.</summary>
    [Reactive]
    public partial bool KillSwitchOn { get; set; }

    /// <summary>Footer: "Not connected" / "Checking…" / "185.12.4.9 · Germany".</summary>
    [Reactive]
    public partial string ConnectionInfoDisplay { get; set; }

    /// <summary>Footer warning text (IP leak and/or weak security). Empty when all good.</summary>
    [Reactive]
    public partial string WarningDisplay { get; set; }

    [Reactive]
    public partial bool BlHasWarning { get; set; }

    #endregion UI

    #region Connection info (public IP, leaks, weak security)

    private PublicIpInfo? _realIp;
    private CancellationTokenSource? _infoCts;

    /// <summary>Fetch the real, un-tunneled IP. Must run before the core and system proxy are up.</summary>
    public async Task CaptureRealIpAsync()
    {
        ConnectionInfoDisplay = "Connecting…";
        _realIp = await IpCheckService.DirectAsync();
    }

    /// <summary>Keep the reason for a failed Connect visible in the footer.</summary>
    public void ShowFailure(string reason)
    {
        NoticeManager.Instance.Enqueue(reason);
        NoticeManager.Instance.SendMessageEx(reason);
        RxSchedulers.MainThreadScheduler.Schedule(() =>
        {
            ConnectionInfoDisplay = "Not connected";
            WarningDisplay = reason;
            BlHasWarning = true;
        });
    }

    public void ClearFailure()
    {
        RxSchedulers.MainThreadScheduler.Schedule(() =>
        {
            WarningDisplay = string.Empty;
            BlHasWarning = false;
        });
    }

    public void OnConnected()
    {
        _ = DispatcherRefreshIconInteraction.HandleSafe(RxVoid.Default);
        _infoCts?.Cancel();
        _infoCts = new CancellationTokenSource();
        _ = RefreshConnectionInfoAsync(_infoCts.Token);
    }

    public void OnDisconnected()
    {
        _ = DispatcherRefreshIconInteraction.HandleSafe(RxVoid.Default);
        _infoCts?.Cancel();
        RxSchedulers.MainThreadScheduler.Schedule(() =>
        {
            ConnectionInfoDisplay = "Not connected";
        ConnectMenuHeader = "Connect";
        AppSearchText = string.Empty;
        UpdateAppRoutingLabel();
        this.WhenAnyValue(x => x.AppSearchText).Subscribe(_ => this.RaisePropertyChanged(nameof(VisibleAppEntries)));
        KillSwitchOn = _config.TunModeItem.KillSwitch;
        this.WhenAnyValue(x => x.KillSwitchOn)
            .Skip(1)
            .SubscribeAsync(async on =>
            {
                _config.TunModeItem.KillSwitch = on;
                await ConfigTextHandler.SaveConfig();
                if (!SysProxyHandler.Engaged)
                {
                    return; // applies on the next Connect
                }
                if (on)
                {
                    await KillSwitchHandler.EngageAsync(_config);
                }
                else
                {
                    await KillSwitchHandler.ReleaseAsync();
                }
            });
            WarningDisplay = string.Empty;
            BlHasWarning = false;
            RunningInfoDisplay = string.Empty;
        });
    }

    private async Task RefreshConnectionInfoAsync(CancellationToken ct)
    {
        RxSchedulers.MainThreadScheduler.Schedule(() => ConnectionInfoDisplay = "Checking IP…");

        var warnings = new List<string>();
        var running = await ConfigTextHandler.GetDefaultServer();
        warnings.AddRange(SecurityAudit.Analyze(running));

        var port = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
        var vpn = await IpCheckService.ViaTunnelAsync(port, ct);
        if (ct.IsCancellationRequested)
        {
            return;
        }

        string info;
        if (vpn == null)
        {
            info = "IP check failed";
        }
        else
        {
            info = vpn.Country.IsNullOrEmpty() ? vpn.Ip : $"{vpn.Ip} · {vpn.Country}";
            if (_realIp != null && vpn.Ip == _realIp.Ip)
            {
                warnings.Insert(0, $"IP leak: the server shows your real IP ({_realIp.Ip}).");
            }
        }

        if (_config.TunModeItem.EnableTun)
        {
            // With Tun, even proxy-ignoring traffic must come out at the VPN.
            var direct = await IpCheckService.DirectAsync(ct);
            if (_realIp != null && direct != null && direct.Ip == _realIp.Ip)
            {
                warnings.Insert(0, $"IP leak: apps bypassing the tunnel show your real IP ({_realIp.Ip}).");
            }
        }
        else if (!SysProxySnapshot.IsWindowsPointingAtLocal(port))
        {
            warnings.Insert(0, "IP leak: Windows proxy is not pointing at the VPN, so apps connect directly.");
        }

        if (ct.IsCancellationRequested)
        {
            return;
        }

        foreach (var w in warnings)
        {
            NoticeManager.Instance.Enqueue(w);
            NoticeManager.Instance.SendMessageEx(w);
        }

        RxSchedulers.MainThreadScheduler.Schedule(() =>
        {
            ConnectionInfoDisplay = info;
            WarningDisplay = string.Join("  ·  ", warnings);
            BlHasWarning = warnings.Count > 0;
        });
    }

    #endregion Connection info (public IP, leaks, weak security)

    public StatusBarViewModel()
    {
        _config = ConfigTextHandler.Config;
        SelectedRouting = new();
        ConnectionInfoDisplay = "Not connected";
        ConnectMenuHeader = "Connect";
        AppSearchText = string.Empty;
        UpdateAppRoutingLabel();
        this.WhenAnyValue(x => x.AppSearchText).Subscribe(_ => this.RaisePropertyChanged(nameof(VisibleAppEntries)));
        KillSwitchOn = _config.TunModeItem.KillSwitch;
        this.WhenAnyValue(x => x.KillSwitchOn)
            .Skip(1)
            .SubscribeAsync(async on =>
            {
                _config.TunModeItem.KillSwitch = on;
                await ConfigTextHandler.SaveConfig();
                if (!SysProxyHandler.Engaged)
                {
                    return; // applies on the next Connect
                }
                if (on)
                {
                    await KillSwitchHandler.EngageAsync(_config);
                }
                else
                {
                    await KillSwitchHandler.ReleaseAsync();
                }
            });
        WarningDisplay = string.Empty;
        RunningServerToolTipText = GetRunningServerToolTipText("-");
        BlSystemProxyPacVisible = Utils.IsWindows();
        BlIsNonWindows = Utils.IsNonWindows();

        if (_config.TunModeItem.EnableTun && AllowEnableTun())
        {
            EnableTun = true;
        }
        else
        {
            _config.TunModeItem.EnableTun = EnableTun = false;
        }

        #region WhenAnyValue && ReactiveCommand

        this.WhenAnyValue(x => x.SelectedRouting)
            .Where(y => y != null && !y.Remarks.IsNullOrEmpty())
            .SubscribeAsync(async _ => await RoutingSelectedChangedAsync());

        SystemProxySelected = (int)_config.SystemProxyItem.SysProxyType;
        this.WhenAnyValue(x => x.SystemProxySelected)
            .Where(y => y >= 0)
            .SubscribeAsync(async _ => await DoSystemProxySelected());

        this.WhenAnyValue(x => x.EnableTun)
            .SubscribeAsync(async _ => await DoEnableTun());

        CopyProxyCmdToClipboardCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await CopyProxyCmdToClipboard();
        });

        ConnectToggleCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            ConnectToggleRequested.Publish();
            await Task.CompletedTask;
        });
        NotifyLeftClickCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            ShowHideWindowRequested.Publish(null);
            await Task.CompletedTask;
        });
        ShowWindowCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            ShowHideWindowRequested.Publish(true);
            await Task.CompletedTask;
        });
        HideWindowCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            ShowHideWindowRequested.Publish(false);
            await Task.CompletedTask;
        });

        AddServerViaClipboardCmd = ReactiveCommand.CreateFromTask(async () =>
            {
                await AddServerViaClipboard();
            });
        AddServerViaScanCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerViaScan();
        });
        SubUpdateCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await UpdateSubscriptionProcess(false);
        });
        SubUpdateViaProxyCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await UpdateSubscriptionProcess(true);
        });

        //System proxy
        SystemProxyClearCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SetListenerType(ESysProxyType.ForcedClear);
        });
        SystemProxySetCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SetListenerType(ESysProxyType.ForcedChange);
        });
        SystemProxyNothingCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SetListenerType(ESysProxyType.Unchanged);
        });
        SystemProxyPacCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SetListenerType(ESysProxyType.Pac);
        });

        #endregion WhenAnyValue && ReactiveCommand

        #region AppEvents

        AppEvents.DispatcherStatisticsRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async result => await UpdateStatistics(result));

        AppEvents.SysProxyChangeRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async result => await SetListenerType(result));

        #endregion AppEvents

        _ = Init();
    }

    private async Task Init()
    {
        await ConfigDbHandler.InitBuiltinRouting();
        await RefreshRoutingsMenu();
        await InboundDisplayStatus();
        // The view refreshes its icon on initialization; interaction handlers are not registered yet.
        await ChangeSystemProxyAsync(_config.SystemProxyItem.SysProxyType, false);
    }

    private async Task CopyProxyCmdToClipboard()
    {
        var cmd = Utils.IsWindows() ? "set" : "export";
        var address = $"{Global.Loopback}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks)}";

        var sb = new StringBuilder();
        sb.AppendLine($"{cmd} http_proxy={Global.HttpProtocol}{address}");
        sb.AppendLine($"{cmd} https_proxy={Global.HttpProtocol}{address}");
        sb.AppendLine($"{cmd} all_proxy={Global.Socks5Protocol}{address}");
        sb.AppendLine("");
        sb.AppendLine($"{cmd} HTTP_PROXY={Global.HttpProtocol}{address}");
        sb.AppendLine($"{cmd} HTTPS_PROXY={Global.HttpProtocol}{address}");
        sb.AppendLine($"{cmd} ALL_PROXY={Global.Socks5Protocol}{address}");

        await SetClipboardDataInteraction.HandleSafe(sb.ToString());
    }

    private async Task AddServerViaClipboard()
    {
        AddServerViaClipboardRequested.Publish();
        await Task.Delay(1000);
    }

    private async Task AddServerViaScan()
    {
        AddServerViaScanRequested.Publish();
        await Task.Delay(1000);
    }

    private async Task UpdateSubscriptionProcess(bool blProxy)
    {
        SubscriptionsUpdateRequested.Publish(blProxy);
        await Task.Delay(1000);
    }

    public async Task RefreshServersBiz()
    {
        //display running server
        var running = await ConfigTextHandler.GetDefaultServer();
        if (running != null)
        {
            RunningServerDisplay = running.GetSummary();
            RunningServerToolTipText = GetRunningServerToolTipText(RunningServerDisplay);
        }
        else
        {
            RunningServerDisplay = ResUI.CheckServerSettings;
            RunningServerToolTipText = GetRunningServerToolTipText(RunningServerDisplay);
        }
    }

    private string GetRunningServerToolTipText(string serverInfo)
    {
        return Utils.IsLinux() ? Global.AppName : serverInfo;
    }

    public async Task<AvailabilityCheckResult?> TestServerAvailability()
    {
        var item = await ConfigTextHandler.GetDefaultServer();
        if (item == null)
        {
            return null;
        }

        await TestServerAvailabilitySub(ResUI.Speedtesting);

        var result = await Task.Run(ConnectionHandler.RunAvailabilityCheck);
        var msg = string.Format(ResUI.TestMeOutput, result.Time, result.Ip);

        var ip = result.GetValidIp();
        if (ip.IsNotEmpty())
        {
            ProfileExManager.Instance.SetTestIpInfo(item.IndexId, ip);
        }
        if (result.Time > 0)
        {
            ProfileExManager.Instance.SetTestDelay(item.IndexId, result.Time);
        }

        NoticeManager.Instance.SendMessageEx(msg);
        await TestServerAvailabilitySub(msg);
        return result;
    }

    private async Task TestServerAvailabilitySub(string msg)
    {
        RxSchedulers.MainThreadScheduler.Schedule(() =>
        {
            _ = TestServerAvailabilityResult(msg);
        });
        await Task.CompletedTask;
    }

    public async Task TestServerAvailabilityResult(string msg)
    {
        RunningInfoDisplay = msg;
        await Task.CompletedTask;
    }

    #region System proxy and Routings

    private async Task SetListenerType(ESysProxyType type)
    {
        if (_config.SystemProxyItem.SysProxyType == type)
        {
            return;
        }
        _config.SystemProxyItem.SysProxyType = type;
        await ChangeSystemProxyAsync(type, true);
        NoticeManager.Instance.SendMessageEx($"{ResUI.TipChangeSystemProxy} - {_config.SystemProxyItem.SysProxyType}");

        SystemProxySelected = (int)_config.SystemProxyItem.SysProxyType;
        await ConfigTextHandler.SaveConfig();
    }

    public async Task ChangeSystemProxyAsync(ESysProxyType type, bool blChange)
    {
        await SysProxyHandler.UpdateSysProxy(_config, false);

        BlSystemProxyClear = type == ESysProxyType.ForcedClear;
        BlSystemProxySet = type == ESysProxyType.ForcedChange;
        BlSystemProxyNothing = type == ESysProxyType.Unchanged;
        BlSystemProxyPac = type == ESysProxyType.Pac;

        if (blChange)
        {
            await DispatcherRefreshIconInteraction.HandleSafe(RxVoid.Default);
        }
    }

    public async Task RefreshRoutingsMenu()
    {
        var routings = await ConfigDbQuery.RoutingItems();

        RoutingItems.ReplaceRange(routings);

        SelectedRouting = routings.FirstOrDefault(t => t.IsActive == true);
    }

    private async Task RoutingSelectedChangedAsync()
    {
        if (SelectedRouting == null)
        {
            return;
        }

        var item = await ConfigDbQuery.GetRoutingItem(SelectedRouting?.Id);
        if (item is null)
        {
            return;
        }

        if (await ConfigDbHandler.SetDefaultRouting(item) == 0)
        {
            NoticeManager.Instance.SendMessageEx(ResUI.TipChangeRouting);
            ReloadRequested.Publish();
            await DispatcherRefreshIconInteraction.HandleSafe(RxVoid.Default);
        }
    }

    private async Task DoSystemProxySelected()
    {
        if (_config.SystemProxyItem.SysProxyType == (ESysProxyType)SystemProxySelected)
        {
            return;
        }
        await SetListenerType((ESysProxyType)SystemProxySelected);
    }

    private async Task DoEnableTun()
    {
        if (_config.TunModeItem.EnableTun == EnableTun)
        {
            return;
        }

        _config.TunModeItem.EnableTun = EnableTun;

        if (EnableTun && AllowEnableTun() == false)
        {
            // When running as a non-administrator, reboot to administrator mode
            if (Utils.IsWindows())
            {
                _config.TunModeItem.EnableTun = false;
                await AppManager.Instance.RebootAsAdmin();
                return;
            }
            else
            {
                var password = await PasswordInputInteraction.HandleSafe(RxVoid.Default);
                if (password.IsNullOrEmpty())
                {
                    _config.TunModeItem.EnableTun = false;
                    return;
                }
            }
        }

        await ConfigTextHandler.SaveConfig();
        ReloadRequested.Publish();
    }

    private bool AllowEnableTun()
    {
        if (Utils.IsWindows())
        {
            return Utils.IsAdministrator();
        }
        else if (Utils.IsLinux())
        {
            return AppManager.Instance.LinuxSudoPwd.IsNotEmpty();
        }
        else if (Utils.IsMacOS())
        {
            return AppManager.Instance.LinuxSudoPwd.IsNotEmpty();
        }
        return false;
    }

    #endregion System proxy and Routings

    #region UI

    public async Task InboundDisplayStatus()
    {
        StringBuilder sb = new();
        sb.Append($"[{EInboundProtocol.mixed}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks)}");
        if (_config.Inbound.First().SecondLocalPortEnabled)
        {
            sb.Append($",{AppManager.Instance.GetLocalPort(EInboundProtocol.socks2)}");
        }
        sb.Append(']');
        InboundDisplay = $"{ResUI.LabLocal}:{sb}";

        if (_config.Inbound.First().AllowLANConn)
        {
            var lan = _config.Inbound.First().NewPort4LAN
                ? $"[{EInboundProtocol.mixed}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks3)}]"
                : $"[{EInboundProtocol.mixed}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks)}]";
            InboundLanDisplay = $"{ResUI.LabLAN}:{lan}";
        }
        else
        {
            InboundLanDisplay = $"{ResUI.LabLAN}:{Global.None}";
        }
        await Task.CompletedTask;
    }

    public async Task UpdateStatistics(ServerSpeedItem update)
    {
        if (!_config.GuiItem.DisplayRealTimeSpeed)
        {
            return;
        }

        try
        {
            if (AppManager.Instance.IsRunningCore(ECoreType.sing_box))
            {
                SpeedProxyDisplay = string.Format(ResUI.SpeedDisplayText, EInboundProtocol.mixed, Utils.HumanFy(update.ProxyUp), Utils.HumanFy(update.ProxyDown));
                SpeedDirectDisplay = string.Empty;
            }
            else
            {
                SpeedProxyDisplay = string.Format(ResUI.SpeedDisplayText, Global.ProxyTag, Utils.HumanFy(update.ProxyUp), Utils.HumanFy(update.ProxyDown));
                SpeedDirectDisplay = string.Format(ResUI.SpeedDisplayText, Global.DirectTag, Utils.HumanFy(update.DirectUp), Utils.HumanFy(update.DirectDown));
            }
        }
        catch
        {
        }
        await Task.CompletedTask;
    }

    #endregion UI
}
