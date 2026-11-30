namespace ServiceLib.Handler;

/// <summary>
/// Windows kill switch built on Windows Defender Firewall.
/// While engaged: outbound traffic is blocked by default, and only the proxy engines,
/// this app, the Tun adapter's own addresses, loopback and the local network may leave.
/// If the VPN drops, nothing else can reach the internet. Disconnect, exit and the next
/// launch (after a crash) put the firewall back exactly as it was.
/// </summary>
public static class KillSwitchHandler
{
    private const string _tag = "KillSwitch";
    private const string _rulePrefix = "v2rayN Kill Switch";
    private static readonly string _stateFile = Utils.GetConfigPath("killswitch_state.json");
    private static readonly string[] _profiles = ["domainprofile", "privateprofile", "publicprofile"];
    private static readonly Lock _lock = new();

    private sealed record ProfileState(string Profile, bool Enabled, string Policy);

    public static bool IsEngaged => File.Exists(_stateFile);

    public static async Task<bool> EngageAsync(Config config)
    {
        if (!Utils.IsWindows() || !Utils.IsAdministrator())
        {
            return false;
        }
        if (IsEngaged)
        {
            return true;
        }

        try
        {
            // 1) Remember the current firewall state per profile.
            var states = new List<ProfileState>();
            foreach (var p in _profiles)
            {
                var show = await NetshAsync($"advfirewall show {p}");
                // If the output can't be read (e.g. localized Windows), assume ON: restoring must never switch the firewall off.
                var enabled = !Regex.IsMatch(show, @"^\s*State\s+OFF\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
                var m = Regex.Match(show, @"^\s*Firewall Policy\s+(\S+)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
                states.Add(new ProfileState(p, enabled, m.Success ? m.Groups[1].Value : "BlockInbound,AllowOutbound"));
            }
            lock (_lock)
            {
                File.WriteAllText(_stateFile, JsonUtils.Serialize(states));
            }

            // 2) Allow rules for what must still get out.
            await RemoveRulesAsync();
            foreach (var exe in AllowedPrograms())
            {
                await NetshAsync($"advfirewall firewall add rule name=\"{_rulePrefix} - {Path.GetFileName(exe)}\" dir=out action=allow program=\"{exe}\" enable=yes");
            }
            var tunV4 = config.TunModeItem.IPv4Address.NullIfEmpty() ?? Global.TunIPv4Address.First();
            var tunV6 = config.TunModeItem.IPv6Address.NullIfEmpty() ?? Global.TunIPv6Address.First();
            await NetshAsync($"advfirewall firewall add rule name=\"{_rulePrefix} - tunnel\" dir=out action=allow localip={tunV4},{tunV6} enable=yes");
            await NetshAsync($"advfirewall firewall add rule name=\"{_rulePrefix} - local network\" dir=out action=allow remoteip=LocalSubnet,127.0.0.0/8,::1 enable=yes");
            await NetshAsync($"advfirewall firewall add rule name=\"{_rulePrefix} - dhcp\" dir=out action=allow protocol=udp remoteport=67,547 enable=yes");

            // 3) Block everything else outbound (keep each profile's inbound policy as it was).
            foreach (var s in states)
            {
                var inbound = s.Policy.Split(',').FirstOrDefault()?.Trim() ?? "BlockInbound";
                await NetshAsync($"advfirewall set {s.Profile} state on");
                await NetshAsync($"advfirewall set {s.Profile} firewallpolicy {inbound},blockoutbound");
            }
            Logging.SaveLog($"{_tag}: engaged");
            return true;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            await ReleaseAsync();
            return false;
        }
    }

    /// <summary>Put the firewall back exactly as it was. Safe to call any time.</summary>
    public static async Task ReleaseAsync()
    {
        if (!Utils.IsWindows() || !Utils.IsAdministrator())
        {
            return;
        }
        List<ProfileState>? states = null;
        lock (_lock)
        {
            if (File.Exists(_stateFile))
            {
                states = JsonUtils.Deserialize<List<ProfileState>>(File.ReadAllText(_stateFile));
            }
        }
        if (states == null)
        {
            return;
        }

        try
        {
            foreach (var s in states)
            {
                await NetshAsync($"advfirewall set {s.Profile} firewallpolicy {s.Policy}");
                await NetshAsync($"advfirewall set {s.Profile} state {(s.Enabled ? "on" : "off")}");
            }
            await RemoveRulesAsync();
            Logging.SaveLog($"{_tag}: released");
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            // Never leave outbound blocked.
            foreach (var p in _profiles)
            {
                await NetshAsync($"advfirewall set {p} firewallpolicy blockinbound,allowoutbound");
            }
        }
        finally
        {
            lock (_lock)
            {
                try { File.Delete(_stateFile); } catch { }
            }
        }
    }

    private static IEnumerable<string> AllowedPrograms()
    {
        yield return Utils.GetExePath();
        foreach (var type in new[] { ECoreType.Xray, ECoreType.sing_box, ECoreType.mihomo })
        {
            var info = CoreInfoManager.Instance.GetCoreInfo(type);
            foreach (var name in info?.CoreExes ?? [])
            {
                var path = Utils.GetBinPath(Utils.GetExeName(name), info!.CoreType.ToString());
                if (File.Exists(path))
                {
                    yield return path;
                }
            }
        }
    }

    private static async Task RemoveRulesAsync()
    {
        var names = new List<string> { "tunnel", "local network", "dhcp" };
        names.AddRange(AllowedPrograms().Select(Path.GetFileName)!);
        foreach (var n in names.Distinct())
        {
            await NetshAsync($"advfirewall firewall delete rule name=\"{_rulePrefix} - {n}\"");
        }
    }

    private static async Task<string> NetshAsync(string args)
    {
        var psi = new ProcessStartInfo("netsh", args)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var p = Process.Start(psi);
        if (p == null)
        {
            return string.Empty;
        }
        var output = await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
        return output;
    }
}
