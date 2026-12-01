using System.Windows.Media;

namespace v2rayN.Converters;

/// <summary>Delay (ms) color: success up to 500, warning above, danger for a failed test (-1). Empty stays primary.</summary>
public class DelayColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var text = value?.ToString();
        if (text.IsNullOrEmpty() || !int.TryParse(text, out var delay))
        {
            return Brush("TextPrimaryBrush");
        }
        return delay switch
        {
            <= 0 => Brush("StatusDangerBrush"),
            <= 500 => Brush("StatusSuccessBrush"),
            _ => Brush("StatusWarningBrush"),
        };
    }

    private static object Brush(string key) => Application.Current.TryFindResource(key) ?? Brushes.Gray;

    public object? ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => null;
}
