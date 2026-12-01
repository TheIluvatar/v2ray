namespace v2rayN.Converters;

/// <summary>Subscription auto-update interval in minutes as "Off", "45 minutes", "12 hours".</summary>
public class IntervalConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var minutes = value is int i ? i : int.TryParse(value?.ToString(), out var p) ? p : 0;
        if (minutes <= 0)
        {
            return "Off";
        }
        if (minutes % 60 == 0)
        {
            var h = minutes / 60;
            return h == 1 ? "Every hour" : $"Every {h} hours";
        }
        return $"Every {minutes} minutes";
    }

    public object? ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => null;
}
