namespace ServiceLib.Handler;

/// <summary>
/// Per-app routing from the footer "Apps" flyout. Works through Tun (process matching).
/// Mode 1 "Only selected apps": selected apps use the VPN, everything else goes direct.
/// Mode 2 "All apps except selected": selected apps go direct, everything else as usual.
/// </summary>
public static class AppRoutingRules
{
    public const int AllApps = 0;
    public const int OnlySelected = 1;
    public const int AllExceptSelected = 2;

    public static int ActiveMode(Config config)
    {
        var t = config.TunModeItem;
        return t.EnableTun && t.AppRoutingMode != AllApps && (t.AppRoutingApps?.Count ?? 0) > 0
            ? t.AppRoutingMode
            : AllApps;
    }

    /// <summary>Rule placed before the user's routing rules (mode 2: excluded apps always direct).</summary>
    public static RulesItem? Before(Config config)
        => ActiveMode(config) == AllExceptSelected ? Rule(config, Global.DirectTag) : null;

    /// <summary>Rule placed after the user's direct/block rules (mode 1: selected apps via VPN).</summary>
    public static RulesItem? After(Config config)
        => ActiveMode(config) == OnlySelected ? Rule(config, Global.ProxyTag) : null;

    /// <summary>Mode 1 ignores the user's "proxy" rules so non-selected apps never use the VPN.</summary>
    public static bool SkipUserProxyRule(Config config, RulesItem rule)
        => ActiveMode(config) == OnlySelected
           && (rule.OutboundTag.IsNullOrEmpty() || rule.OutboundTag == Global.ProxyTag);

    private static RulesItem Rule(Config config, string outbound) => new()
    {
        Id = Utils.GetGuid(false),
        Enabled = true,
        Remarks = "Apps routing",
        OutboundTag = outbound,
        Process = [.. config.TunModeItem.AppRoutingApps!.Select(a => Path.GetFileName(a.Trim())).Where(a => a.IsNotEmpty()).Distinct(StringComparer.OrdinalIgnoreCase)],
    };
}
