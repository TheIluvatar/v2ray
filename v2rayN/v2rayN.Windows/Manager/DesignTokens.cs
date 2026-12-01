using System.Windows.Media;

namespace v2rayN.Manager;

/// <summary>
/// Design tokens from the Figma file (Color collection, Light/Dark modes; Typography collection).
/// One accent, same as Proxy Settler: #155DFC light, #51A2FF dark.
/// Published as {Name}Color / {Name}Brush DynamicResources so every view follows a theme switch.
/// </summary>
public static class DesignTokens
{
    private static readonly Dictionary<string, (string Light, string Dark)> _colors = new()
    {
        ["AppBg"] = ("#F3F3F3", "#202020"),             // bg/app
        ["Layer"] = ("#FFFFFF", "#2C2C2C"),             // bg/layer
        ["LayerAlt"] = ("#F9F9F9", "#272727"),          // bg/layer-alt
        ["SubtleHover"] = ("#EBEBEB", "#333333"),       // bg/subtle-hover
        ["SubtlePressed"] = ("#E5E5E5", "#3D3D3D"),     // bg/subtle-pressed
        ["Selected"] = ("#EBEBEB", "#333333"),          // bg/selected
        ["Accent"] = ("#155DFC", "#51A2FF"),            // bg/accent
        ["AccentHover"] = ("#1447E6", "#2B7FFF"),       // bg/accent-hover
        ["AccentSubtle"] = ("#EFF6FF", "#172554"),      // bg/accent-subtle
        ["TextPrimary"] = ("#141414", "#FAFAFA"),       // text/primary
        ["TextSecondary"] = ("#5C5C5C", "#A0A0A0"),     // text/secondary
        ["TextTertiary"] = ("#7A7A7A", "#7A7A7A"),      // text/tertiary
        ["TextOnAccent"] = ("#FFFFFF", "#000000"),      // text/on-accent
        ["TextAccent"] = ("#155DFC", "#51A2FF"),        // text/accent
        ["IconPrimary"] = ("#141414", "#FAFAFA"),       // icon/primary
        ["IconSecondary"] = ("#5C5C5C", "#A0A0A0"),     // icon/secondary
        ["IconAccent"] = ("#155DFC", "#51A2FF"),        // icon/accent
        ["BorderDefault"] = ("#E5E5E5", "#3D3D3D"),     // border/default
        ["BorderStrong"] = ("#D1D1D1", "#5C5C5C"),      // border/strong
        ["BorderAccent"] = ("#155DFC", "#51A2FF"),      // border/accent
        ["StatusSuccess"] = ("#0F7B0F", "#6CCB5F"),     // status/success
        ["StatusWarning"] = ("#9D5D00", "#FCE100"),     // status/warning
        ["StatusDanger"] = ("#C42B1C", "#FF99A4"),      // status/danger
        ["Shadow"] = ("#000000", "#000000"),
    };

    public static bool IsDark { get; private set; }

    public static Color Get(string name)
    {
        var (light, dark) = _colors[name];
        return (Color)ColorConverter.ConvertFromString(IsDark ? dark : light);
    }

    /// <summary>Publish {Name}Color and {Name}Brush resources for the current mode.</summary>
    public static void Apply(bool dark)
    {
        IsDark = dark;
        var res = Application.Current.Resources;
        foreach (var name in _colors.Keys)
        {
            var c = Get(name);
            var brush = new SolidColorBrush(c);
            brush.Freeze();
            res[name + "Color"] = c;
            res[name + "Brush"] = brush;
        }
    }

    /// <summary>
    /// Typography (Figma: caption 12/16, body 14/20, body-large 16/24, subtitle 21/28, title 27/36).
    /// The "Text size" setting moves the body size; the rest keeps the same steps around it.
    /// </summary>
    public static void ApplyFontSize(double body)
    {
        if (body < 10 || body > 20)
        {
            body = 14;
        }
        var res = Application.Current.Resources;
        res["FontCaption"] = body - 2;
        res["FontBody"] = body;
        res["FontBodyLarge"] = body + 2;
        res["FontSubtitle"] = body + 7;
        res["FontTitle"] = body + 13;
        // Legacy keys still referenced by a few templates.
        res["StdFontSize"] = body;
        res["StdFontSize1"] = body + 1;
        res["StdFontSize-1"] = body - 1;
    }
}
