using System.Windows.Media;

namespace v2rayN.Manager;

/// <summary>
/// Design tokens from the Figma file (Color collection, Light/Dark modes).
/// One accent, same as Proxy Settler: #155DFC light, #51A2FF dark.
/// Exposed as DynamicResources so they follow the theme switch.
/// </summary>
public static class DesignTokens
{
    private static readonly Dictionary<string, (string Light, string Dark)> _colors = new()
    {
        ["AppBg"] = ("#F3F3F3", "#202020"),
        ["Layer"] = ("#FFFFFF", "#2C2C2C"),
        ["LayerAlt"] = ("#F9F9F9", "#272727"),
        ["SubtleHover"] = ("#EBEBEB", "#333333"),
        ["Accent"] = ("#155DFC", "#51A2FF"),
        ["AccentHover"] = ("#1447E6", "#2B7FFF"),
        ["AccentSubtle"] = ("#EFF6FF", "#172554"),
        ["TextPrimary"] = ("#141414", "#FAFAFA"),
        ["TextSecondary"] = ("#5C5C5C", "#A0A0A0"),
        ["TextTertiary"] = ("#7A7A7A", "#7A7A7A"),
        ["TextOnAccent"] = ("#FFFFFF", "#000000"),
        ["BorderDefault"] = ("#E5E5E5", "#3D3D3D"),
        ["StatusSuccess"] = ("#0F7B0F", "#6CCB5F"),
        ["StatusWarning"] = ("#9D5D00", "#FCE100"),
        ["StatusDanger"] = ("#C42B1C", "#FF99A4"),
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
}
