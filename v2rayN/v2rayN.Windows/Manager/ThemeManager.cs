using System.Runtime.InteropServices;
using System.Windows.Interop;
using Microsoft.Win32;

namespace v2rayN.Manager;

/// <summary>
/// Light / Dark / Use system setting, plus text size. Native title bars follow the theme
/// (DWMWA_USE_IMMERSIVE_DARK_MODE), so every window looks like a Windows 11 app.
/// </summary>
public static class ThemeManager
{
    public const int DefaultFontSize = 14;
    private static bool _hooked;

    public static string CurrentTheme => ConfigTextHandler.Config.UiItem.CurrentTheme is { Length: > 0 } t ? t : nameof(ETheme.FollowSystem);

    public static int CurrentFontSize
    {
        get
        {
            var s = ConfigTextHandler.Config.UiItem.CurrentFontSize;
            return s is >= 12 and <= 18 ? s : DefaultFontSize;
        }
    }

    public static void Init()
    {
        if (!_hooked)
        {
            _hooked = true;
            SystemEvents.UserPreferenceChanged += (_, e) =>
            {
                if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color
                    && CurrentTheme == nameof(ETheme.FollowSystem))
                {
                    Application.Current?.Dispatcher.Invoke(Apply);
                }
            };
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
                new RoutedEventHandler((s, _) => ApplyTitleBar((Window)s)));
        }
        Apply();
    }

    public static void Apply()
    {
        DesignTokens.Apply(IsDarkEffective());
        DesignTokens.ApplyFontSize(CurrentFontSize);
        foreach (Window w in Application.Current.Windows)
        {
            ApplyTitleBar(w);
        }
    }

    public static async Task SetThemeAsync(string theme)
    {
        ConfigTextHandler.Config.UiItem.CurrentTheme = theme;
        Apply();
        await ConfigTextHandler.SaveConfig();
    }

    public static async Task SetFontSizeAsync(int size)
    {
        ConfigTextHandler.Config.UiItem.CurrentFontSize = size;
        Apply();
        await ConfigTextHandler.SaveConfig();
    }

    public static bool IsDarkEffective() => CurrentTheme switch
    {
        nameof(ETheme.Dark) => true,
        nameof(ETheme.Light) => false,
        _ => SystemUsesDark(),
    };

    private static bool SystemUsesDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch
        {
            return false;
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private static void ApplyTitleBar(Window w)
    {
        try
        {
            var hwnd = new WindowInteropHelper(w).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }
            var dark = DesignTokens.IsDark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
            // Rounded corners (Windows 11 default for top-level windows, explicit for dialogs).
            var round = 2;
            DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
        }
        catch
        {
        }
    }
}
