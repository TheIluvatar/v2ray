using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using v2rayN.Manager;
using v2rayN.Views;

namespace v2rayN.Common;

/// <summary>
/// Build check: "V2Ray.exe --ui-snapshots &lt;dir&gt;" opens every window in light and dark,
/// renders each to a PNG and exits. Used by CI to prove every view loads and to compare with Figma.
/// </summary>
internal static class UiSnapshot
{
    public static async Task RunAsync(string dir, Window main)
    {
        Directory.CreateDirectory(dir);
        var log = new StringBuilder();
        // Demo servers so the list, chips and running-row styles are visible.
        if (main is MainWindow mw && mw.ViewModel is { } vm)
        {
            var demo = string.Join("\n",
                "vless://b831381d-6324-4d53-ad4f-8cda48b30811@de1.example.net:443?security=reality&type=tcp&sni=www.microsoft.com&pbk=Zp2Fx8Wk3bQe1mN0Lq7Tc4Yh9Rd6Gs5Jv&sid=6ba8#Germany%2001",
                "vless://b831381d-6324-4d53-ad4f-8cda48b30811@nl2.example.net:443?security=reality&type=grpc#Netherlands%2002",
                "trojan://secret@fr3.example.net:443?security=tls&type=tcp#France%2003",
                "ss://YWVzLTI1Ni1nY206cGFzcw@ae1.example.net:8388#UAE%2001");
            await vm.AddServerViaClipboardAsync(demo);
            await Task.Delay(1500);
        }
        foreach (var dark in new[] { false, true })
        {
            ConfigTextHandler.Config.UiItem.CurrentTheme = dark ? nameof(ETheme.Dark) : nameof(ETheme.Light);
            ThemeManager.Apply();
            var suffix = dark ? "dark" : "light";
            await Shoot(main, Path.Combine(dir, $"main-{suffix}.png"), log, close: false);

            var windows = new (string Name, Func<Window> Make)[]
            {
                ("options", () => new OptionSettingWindow { ViewModel = new OptionSettingViewModel() }),
                ("routing", () => new RoutingSettingWindow { ViewModel = new RoutingSettingViewModel() }),
                ("routing-ruleset", () => new RoutingRuleSettingWindow { ViewModel = new RoutingRuleSettingViewModel(new RoutingItem { Remarks = "Whitelist", RuleSet = "[]" }) }),
                ("routing-rule", () => new RoutingRuleDetailsWindow { ViewModel = new RoutingRuleDetailsViewModel(new RulesItem { OutboundTag = "proxy" }) }),
                ("dns", () => new DNSSettingWindow { ViewModel = new DNSSettingViewModel() }),
                ("hotkeys", () => new GlobalHotkeySettingWindow { ViewModel = new GlobalHotkeySettingViewModel() }),
                ("subscriptions", () => new SubSettingWindow { ViewModel = new SubSettingViewModel() }),
                ("subscription-edit", () => new SubEditWindow { ViewModel = new SubEditViewModel(new SubItem { Remarks = "Free Nodes", Url = "https://sub.example.net/api" }) }),
                ("server-vless", () => new AddServerWindow { ViewModel = new AddServerViewModel(new ProfileItem { ConfigType = EConfigType.VLESS, Remarks = "Germany 01", Address = "de1.example.net", Port = 443, StreamSecurity = Global.StreamSecurityReality, Network = "tcp" }) }),
                ("server-custom", () => new AddServer2Window { ViewModel = new AddServer2ViewModel(new ProfileItem { ConfigType = EConfigType.Custom, Remarks = "My Xray JSON" }) }),
                ("server-policy", () => new AddGroupServerWindow { ViewModel = new AddGroupServerViewModel(new ProfileItem { ConfigType = EConfigType.PolicyGroup, Remarks = "Fastest" }) }),
                ("select-server", () => new ProfilesSelectWindow { ViewModel = new ProfilesSelectViewModel() }),
                ("share", () => new ShareWindow("Germany 01", "vless://b831381d-6324-4d53-ad4f-8cda48b30811@de1.example.net:443?security=reality#Germany%2001")),
                ("camera", () => new CameraScanWindow()),
            };
            foreach (var (name, make) in windows)
            {
                try
                {
                    var w = make();
                    w.Owner = main;
                    w.WindowStartupLocation = WindowStartupLocation.Manual;
                    w.Left = 0;
                    w.Top = 0;
                    w.Show();
                    await Shoot(w, Path.Combine(dir, $"{name}-{suffix}.png"), log, close: true);
                }
                catch (Exception ex)
                {
                    log.AppendLine($"FAIL {name}-{suffix}: {ex}");
                }
            }
        }
        await File.WriteAllTextAsync(Path.Combine(dir, "snapshots.log"), log.ToString());
    }

    private static async Task Shoot(Window w, string file, StringBuilder log, bool close)
    {
        try
        {
            await Task.Delay(1500);
            w.UpdateLayout();
            var root = (FrameworkElement)w.Content;
            var dpi = VisualTreeHelper.GetDpi(w);
            var bmp = new RenderTargetBitmap(
                (int)Math.Ceiling(root.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(root.ActualHeight * dpi.DpiScaleY),
                dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            var bg = new DrawingVisual();
            using (var dc = bg.RenderOpen())
            {
                dc.DrawRectangle(w.Background, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
            }
            bmp.Render(bg);
            bmp.Render(root);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            await using var fs = File.Create(file);
            enc.Save(fs);
            log.AppendLine($"OK {Path.GetFileName(file)} {root.ActualWidth}x{root.ActualHeight}");
        }
        catch (Exception ex)
        {
            log.AppendLine($"FAIL {Path.GetFileName(file)}: {ex}");
        }
        if (close)
        {
            w.Close();
        }
    }
}
