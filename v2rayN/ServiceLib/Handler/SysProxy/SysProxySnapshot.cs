// Every public entry point checks Utils.IsWindows() before touching WinINet.
#pragma warning disable CA1416

using static ServiceLib.Handler.SysProxy.ProxySettingWindows;

namespace ServiceLib.Handler.SysProxy;

/// <summary>Proxy settings of one WinINet connection ("" = LAN).</summary>
public sealed record WinProxyState(int Flags, string? Server, string? Bypass, string? AutoConfigUrl);

/// <summary>
/// Remembers how Windows' proxy was set before Connect, and puts it back on Disconnect,
/// on app exit, and on the next start if the app crashed while connected.
/// The snapshot lives on disk so a crash can't leave Windows pointing at a dead local proxy.
/// </summary>
public static class SysProxySnapshot
{
    private const string _tag = "SysProxySnapshot";
    private static readonly string _file = Utils.GetConfigPath("sysproxy_snapshot.json");
    private static readonly Lock _lock = new();

    public static bool HasPending => File.Exists(_file);

    /// <summary>Capture current Windows proxy settings. Does nothing if a snapshot is already pending.</summary>
    public static void Capture()
    {
        if (!Utils.IsWindows())
        {
            return;
        }
        lock (_lock)
        {
            if (HasPending)
            {
                return;
            }
            try
            {
                var map = new Dictionary<string, WinProxyState>();
                if (Query(null) is { } lan)
                {
                    map[string.Empty] = Sanitize(lan);
                }
                foreach (var name in SafeRasEntries())
                {
                    if (Query(name) is { } st)
                    {
                        map[name] = Sanitize(st);
                    }
                }
                File.WriteAllText(_file, JsonUtils.Serialize(map));
            }
            catch (Exception ex)
            {
                Logging.SaveLog(_tag, ex);
            }
        }
    }

    /// <summary>Restore the captured settings and delete the snapshot. Returns false if there was nothing to restore.</summary>
    public static bool Restore()
    {
        if (!Utils.IsWindows())
        {
            return false;
        }
        lock (_lock)
        {
            if (!HasPending)
            {
                return false;
            }
            try
            {
                var map = JsonUtils.Deserialize<Dictionary<string, WinProxyState>>(File.ReadAllText(_file)) ?? [];
                if (map.Count == 0)
                {
                    ProxySettingWindows.UnsetProxy();
                }
                foreach (var (name, st) in map)
                {
                    Apply(name.IsNullOrEmpty() ? null : name, st);
                }
            }
            catch (Exception ex)
            {
                Logging.SaveLog(_tag, ex);
                // Never leave Windows pointing at our (now stopped) local proxy.
                try { ProxySettingWindows.UnsetProxy(); } catch { }
            }
            finally
            {
                try { File.Delete(_file); } catch { }
            }
            return true;
        }
    }

    /// <summary>True if Windows' LAN proxy currently points at our local inbound (used for leak checks).</summary>
    public static bool IsWindowsPointingAtLocal(int port)
    {
        if (!Utils.IsWindows())
        {
            return true;
        }
        try
        {
            var st = Query(null);
            if (st == null)
            {
                return false;
            }
            var proxyOn = (st.Flags & (int)PerConnFlags.PROXY_TYPE_PROXY) != 0
                          && (st.Server ?? string.Empty).Contains($"{Global.Loopback}:{port}");
            var pacOn = (st.Flags & (int)PerConnFlags.PROXY_TYPE_AUTO_PROXY_URL) != 0
                        && (st.AutoConfigUrl ?? string.Empty).Contains(Global.Loopback);
            return proxyOn || pacOn;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// If the captured state already points at our own local proxy (left over from stock v2rayN
    /// or a crash), restoring it would break the internet. Treat that as "no proxy".
    /// </summary>
    private static WinProxyState Sanitize(WinProxyState st)
    {
        var ownServer = st.Server is { } s && s.Contains(Global.Loopback, StringComparison.OrdinalIgnoreCase);
        var ownPac = st.AutoConfigUrl is { } u && u.Contains(Global.Loopback, StringComparison.OrdinalIgnoreCase);
        var flags = st.Flags;
        if (ownServer)
        {
            flags &= ~(int)PerConnFlags.PROXY_TYPE_PROXY;
        }
        if (ownPac)
        {
            flags &= ~(int)PerConnFlags.PROXY_TYPE_AUTO_PROXY_URL;
        }
        flags |= (int)PerConnFlags.PROXY_TYPE_DIRECT;
        return new WinProxyState(flags, ownServer ? string.Empty : st.Server, st.Bypass, ownPac ? string.Empty : st.AutoConfigUrl);
    }

    private static IEnumerable<string> SafeRasEntries()
    {
        try
        {
            return ProxySettingWindows.EnumerateRasEntries().ToList();
        }
        catch
        {
            return [];
        }
    }

    private static readonly PerConnOption[] _options =
    [
        PerConnOption.INTERNET_PER_CONN_FLAGS,
        PerConnOption.INTERNET_PER_CONN_PROXY_SERVER,
        PerConnOption.INTERNET_PER_CONN_PROXY_BYPASS,
        PerConnOption.INTERNET_PER_CONN_AUTOCONFIG_URL,
    ];

    [SupportedOSPlatform("windows")]
    private static WinProxyState? Query(string? connectionName)
    {
        var optSize = Marshal.SizeOf<InternetConnectionOption>();
        var options = new InternetConnectionOption[_options.Length];
        for (var i = 0; i < options.Length; i++)
        {
            options[i].m_Option = _options[i];
        }

        var optionsPtr = Marshal.AllocCoTaskMem(optSize * options.Length);
        var list = new InternetPerConnOptionList
        {
            dwSize = Marshal.SizeOf<InternetPerConnOptionList>(),
            szConnection = connectionName == null ? nint.Zero : Marshal.StringToHGlobalAuto(connectionName),
            dwOptionCount = options.Length,
            dwOptionError = 0,
            options = optionsPtr,
        };
        for (var i = 0; i < options.Length; i++)
        {
            Marshal.StructureToPtr(options[i], optionsPtr + (i * optSize), false);
        }
        var listPtr = Marshal.AllocCoTaskMem(list.dwSize);
        Marshal.StructureToPtr(list, listPtr, false);

        try
        {
            var size = list.dwSize;
            if (!Native.InternetQueryOption(nint.Zero, InternetOption.INTERNET_OPTION_PER_CONNECTION_OPTION, listPtr, ref size))
            {
                return null;
            }

            var flags = 0;
            string? server = null, bypass = null, pac = null;
            for (var i = 0; i < options.Length; i++)
            {
                var o = Marshal.PtrToStructure<InternetConnectionOption>(optionsPtr + (i * optSize));
                if (i == 0)
                {
                    flags = o.m_Value.m_Int;
                    continue;
                }
                var p = o.m_Value.m_StringPtr;
                var str = p == nint.Zero ? null : Marshal.PtrToStringAuto(p);
                if (p != nint.Zero)
                {
                    Marshal.FreeHGlobal(p); // WinINet allocates these with GlobalAlloc
                }
                switch (i)
                {
                    case 1: server = str; break;
                    case 2: bypass = str; break;
                    case 3: pac = str; break;
                }
            }
            return new WinProxyState(flags, server, bypass, pac);
        }
        finally
        {
            if (list.szConnection != nint.Zero)
            {
                Marshal.FreeHGlobal(list.szConnection);
            }
            Marshal.FreeCoTaskMem(optionsPtr);
            Marshal.FreeCoTaskMem(listPtr);
        }
    }

    [SupportedOSPlatform("windows")]
    private static void Apply(string? connectionName, WinProxyState st)
    {
        var optSize = Marshal.SizeOf<InternetConnectionOption>();
        var options = new InternetConnectionOption[_options.Length];
        options[0].m_Option = PerConnOption.INTERNET_PER_CONN_FLAGS;
        options[0].m_Value.m_Int = st.Flags;
        var strings = new[] { st.Server ?? string.Empty, st.Bypass ?? string.Empty, st.AutoConfigUrl ?? string.Empty };
        for (var i = 1; i < options.Length; i++)
        {
            options[i].m_Option = _options[i];
            options[i].m_Value.m_StringPtr = Marshal.StringToHGlobalAuto(strings[i - 1]);
        }

        var optionsPtr = Marshal.AllocCoTaskMem(optSize * options.Length);
        for (var i = 0; i < options.Length; i++)
        {
            Marshal.StructureToPtr(options[i], optionsPtr + (i * optSize), false);
        }
        var list = new InternetPerConnOptionList
        {
            dwSize = Marshal.SizeOf<InternetPerConnOptionList>(),
            szConnection = connectionName == null ? nint.Zero : Marshal.StringToHGlobalAuto(connectionName),
            dwOptionCount = options.Length,
            dwOptionError = 0,
            options = optionsPtr,
        };
        var listPtr = Marshal.AllocCoTaskMem(list.dwSize);
        Marshal.StructureToPtr(list, listPtr, false);

        try
        {
            if (Native.InternetSetOption(nint.Zero, InternetOption.INTERNET_OPTION_PER_CONNECTION_OPTION, listPtr, list.dwSize))
            {
                Native.InternetSetOption(nint.Zero, InternetOption.INTERNET_OPTION_SETTINGS_CHANGED, nint.Zero, 0);
                Native.InternetSetOption(nint.Zero, InternetOption.INTERNET_OPTION_REFRESH, nint.Zero, 0);
            }
            else
            {
                Logging.SaveLog(_tag, new Exception($"InternetSetOption failed: {Marshal.GetLastPInvokeError()}"));
            }
        }
        finally
        {
            for (var i = 1; i < options.Length; i++)
            {
                Marshal.FreeHGlobal(options[i].m_Value.m_StringPtr);
            }
            if (list.szConnection != nint.Zero)
            {
                Marshal.FreeHGlobal(list.szConnection);
            }
            Marshal.FreeCoTaskMem(optionsPtr);
            Marshal.FreeCoTaskMem(listPtr);
        }
    }

    private static class Native
    {
        [DllImport("WinInet.dll", SetLastError = true, CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool InternetQueryOption(nint hInternet, InternetOption dwOption, nint lpBuffer, ref int lpdwBufferLength);

        [DllImport("WinInet.dll", SetLastError = true, CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool InternetSetOption(nint hInternet, InternetOption dwOption, nint lpBuffer, int dwBufferLength);
    }
}
