using System.Windows.Media;

namespace v2rayN.Base;

/// <summary>
/// Lucide icons (ISC license, lucide.dev), converted from the official SVGs to WPF path data.
/// Generated; add icons by converting the SVG in lucide/icons/&lt;name&gt;.svg.
/// </summary>
public static class Icons
{
    private static readonly Dictionary<string, string> _data = new()
    {
        ["server"] = "M 4.0 2.0 h 16.0 a 2.0 2.0 0 0 1 2.0 2.0 v 4.0 a 2.0 2.0 0 0 1 -2.0 2.0 h -16.0 a 2.0 2.0 0 0 1 -2.0 -2.0 v -4.0 a 2.0 2.0 0 0 1 2.0 -2.0 Z M 4.0 14.0 h 16.0 a 2.0 2.0 0 0 1 2.0 2.0 v 4.0 a 2.0 2.0 0 0 1 -2.0 2.0 h -16.0 a 2.0 2.0 0 0 1 -2.0 -2.0 v -4.0 a 2.0 2.0 0 0 1 2.0 -2.0 Z M 6.0 6.0 L 6.01 6.0 M 6.0 18.0 L 6.01 18.0",
        ["settings"] = "M 9.671 4.136 a 2.34 2.34 0 0 1 4.659 0 2.34 2.34 0 0 0 3.319 1.915 2.34 2.34 0 0 1 2.33 4.033 2.34 2.34 0 0 0 0 3.831 2.34 2.34 0 0 1 -2.33 4.033 2.34 2.34 0 0 0 -3.319 1.915 2.34 2.34 0 0 1 -4.659 0 2.34 2.34 0 0 0 -3.32 -1.915 2.34 2.34 0 0 1 -2.33 -4.033 2.34 2.34 0 0 0 0 -3.831 A 2.34 2.34 0 0 1 6.35 6.051 a 2.34 2.34 0 0 0 3.319 -1.915 M 9.0 12.0 a 3.0 3.0 0 1 0 6.0 0 a 3.0 3.0 0 1 0 -6.0 0",
        ["chevron-down"] = "m 6 9 6 6 6 -6",
        ["chevron-up"] = "m 18 15 -6 -6 -6 6",
        ["sun-moon"] = "M 12 2 v 2 M 14.837 16.385 a 6 6 0 1 1 -7.223 -7.222 c .624 -.147 .97 .66 .715 1.248 a 4 4 0 0 0 5.26 5.259 c .589 -.255 1.396 .09 1.248 .715 M 16 12 a 4 4 0 0 0 -4 -4 m 19 5 -1.256 1.256 M 20 12 h 2",
        ["power"] = "M 12 2 v 10 M 18.4 6.6 a 9 9 0 1 1 -12.77 .04",
        ["loader-circle"] = "M 21 12 a 9 9 0 1 1 -6.219 -8.56",
        ["rotate-ccw"] = "M 3 12 a 9 9 0 1 0 9 -9 9.75 9.75 0 0 0 -6.74 2.74 L 3 8 M 3 3 v 5 h 5",
        ["refresh-cw"] = "M 3 12 a 9 9 0 0 1 9 -9 9.75 9.75 0 0 1 6.74 2.74 L 21 8 M 21 3 v 5 h -5 M 21 12 a 9 9 0 0 1 -9 9 9.75 9.75 0 0 1 -6.74 -2.74 L 3 16 M 8 16 H 3 v 5",
        ["gauge"] = "m 12 14 4 -4 M 3.34 19 a 10 10 0 1 1 17.32 0",
        ["pencil"] = "M 21.174 6.812 a 1 1 0 0 0 -3.986 -3.987 L 3.842 16.174 a 2 2 0 0 0 -.5 .83 l -1.321 4.352 a .5 .5 0 0 0 .623 .622 l 4.353 -1.32 a 2 2 0 0 0 .83 -.497 z m 15 5 4 4",
        ["plus"] = "M 5 12 h 14 M 12 5 v 14",
        ["search"] = "m 21 21 -4.34 -4.34 M 3.0 11.0 a 8.0 8.0 0 1 0 16.0 0 a 8.0 8.0 0 1 0 -16.0 0",
        ["shield-check"] = "M 20 13 c 0 5 -3.5 7.5 -7.66 8.95 a 1 1 0 0 1 -.67 -.01 C 7.5 20.5 4 18 4 13 V 6 a 1 1 0 0 1 1 -1 c 2 0 4.5 -1.2 6.24 -2.72 a 1.17 1.17 0 0 1 1.52 0 C 14.51 3.81 17 5 19 5 a 1 1 0 0 1 1 1 z m 9 12 2 2 4 -4",
        ["app-window"] = "M 4.0 4.0 h 16.0 a 2.0 2.0 0 0 1 2.0 2.0 v 12.0 a 2.0 2.0 0 0 1 -2.0 2.0 h -16.0 a 2.0 2.0 0 0 1 -2.0 -2.0 v -12.0 a 2.0 2.0 0 0 1 2.0 -2.0 Z M 14 4 v 4 M 18 4 v 4 M 2 8 h 20",
        ["check"] = "M 20 6 9 17 l -5 -5",
        ["globe"] = "M 2.0 12.0 a 10.0 10.0 0 1 0 20.0 0 a 10.0 10.0 0 1 0 -20.0 0 M 12 2 a 14.5 14.5 0 0 0 0 20 14.5 14.5 0 0 0 0 -20 M 2 12 h 20",
        ["triangle-exclamation-point"] = "m 21.73 18 -8 -14 a 2 2 0 0 0 -3.48 0 l -8 14 A 2 2 0 0 0 4 21 h 16 a 2 2 0 0 0 1.73 -3 M 12 9 v 4 M 12 17 h .01",
        ["download"] = "M 12 15 V 3 M 21 15 v 4 a 2 2 0 0 1 -2 2 H 5 a 2 2 0 0 1 -2 -2 v -4 m 7 10 5 5 5 -5",
        ["clipboard-paste"] = "M 12 14 h 8 M 16 4 h 2 a 2 2 0 0 1 2 2 v 2.37 m 17 17 3 -3 -3 -3 M 8 4 H 6 a 2 2 0 0 0 -2 2 v 14 a 2 2 0 0 0 2 2 h 12 a 2 2 0 0 0 2 -2 v -.37 M 9.0 2.0 h 6.0 a 1.0 1.0 0 0 1 1.0 1.0 v 2.0 a 1.0 1.0 0 0 1 -1.0 1.0 h -6.0 a 1.0 1.0 0 0 1 -1.0 -1.0 v -2.0 a 1.0 1.0 0 0 1 1.0 -1.0 Z",
        ["scan-qr-code"] = "M 17 12 v 4 a 1 1 0 0 1 -1 1 h -4 M 17 3 h 2 a 2 2 0 0 1 2 2 v 2 M 17 8 V 7 M 21 17 v 2 a 2 2 0 0 1 -2 2 h -2 M 3 7 V 5 a 2 2 0 0 1 2 -2 h 2 M 7 17 h .01 M 7 21 H 5 a 2 2 0 0 1 -2 -2 v -2 M 8.0 7.0 h 3.0 a 1.0 1.0 0 0 1 1.0 1.0 v 3.0 a 1.0 1.0 0 0 1 -1.0 1.0 h -3.0 a 1.0 1.0 0 0 1 -1.0 -1.0 v -3.0 a 1.0 1.0 0 0 1 1.0 -1.0 Z",
        ["camera"] = "M 13.997 4 a 2 2 0 0 1 1.76 1.05 l .486 .9 A 2 2 0 0 0 18.003 7 H 20 a 2 2 0 0 1 2 2 v 9 a 2 2 0 0 1 -2 2 H 4 a 2 2 0 0 1 -2 -2 V 9 a 2 2 0 0 1 2 -2 h 1.997 a 2 2 0 0 0 1.759 -1.048 l .489 -.904 A 2 2 0 0 1 10.004 4 z M 9.0 13.0 a 3.0 3.0 0 1 0 6.0 0 a 3.0 3.0 0 1 0 -6.0 0",
    };

    private static readonly Dictionary<string, Geometry> _cache = [];

    public static Geometry? Get(string name)
    {
        if (_cache.TryGetValue(name, out var g))
        {
            return g;
        }
        if (!_data.TryGetValue(name, out var d))
        {
            return null;
        }
        try
        {
            g = Geometry.Parse(d);
            g.Freeze();
        }
        catch (FormatException)
        {
            return null; // never crash the UI over an icon
        }
        _cache[name] = g;
        return g;
    }

    public static IEnumerable<string> Names => _data.Keys;
}
