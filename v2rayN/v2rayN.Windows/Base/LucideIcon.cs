using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

namespace v2rayN.Base;

/// <summary>
/// Draws a Lucide icon (ported from Proxy Settler) (24x24 grid) at any size while keeping the rendered stroke
/// at a fixed pixel width (1.2px by default, matching the Figma icon components).
/// </summary>
public sealed class LucideIcon : Viewbox
{
    private readonly Path _path;

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(string), typeof(LucideIcon),
        new PropertyMetadata(null, (d, _) => ((LucideIcon)d).UpdateGeometry()));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(LucideIcon),
        new PropertyMetadata(Brushes.Black, (d, e) => ((LucideIcon)d)._path.Stroke = (Brush)e.NewValue));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(LucideIcon),
        new PropertyMetadata(16.0, (d, _) => ((LucideIcon)d).UpdateSize()));

    public static readonly DependencyProperty StrokeWidthProperty = DependencyProperty.Register(
        nameof(StrokeWidth), typeof(double), typeof(LucideIcon),
        new PropertyMetadata(1.5, (d, _) => ((LucideIcon)d).UpdateSize()));

    public LucideIcon()
    {
        _path = new Path
        {
            Stroke = Stroke,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            RenderTransformOrigin = new Point(0.5, 0.5),
        };
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(_path);
        Child = canvas;
        Stretch = Stretch.Uniform;
        SnapsToDevicePixels = true;
        UpdateSize();
    }

    /// <summary>Icon name from <see cref="Icons"/>, e.g. "globe".</summary>
    public string? Icon { get => (string?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public double StrokeWidth { get => (double)GetValue(StrokeWidthProperty); set => SetValue(StrokeWidthProperty, value); }

    /// <summary>The inner path, exposed so callers can rotate it (spinner).</summary>
    public Path Glyph => _path;

    private void UpdateGeometry() => _path.Data = Icon is null ? null : Icons.Get(Icon);

    private void UpdateSize()
    {
        Width = Size;
        Height = Size;
        // The Viewbox scales everything by Size/24, so pre-scale the pen to land on StrokeWidth px.
        _path.StrokeThickness = StrokeWidth * 24.0 / Size;
    }
}
