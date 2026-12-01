using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

namespace v2rayN.Base;

/// <summary>
/// Draws a Lucide icon (24x24 grid) at any size. Stroke is 2 grid units like Lucide and the Figma
/// icon components (1.33px at 16px, 1.67px at 20px). Stroke inherits the parent's Foreground,
/// so icons in buttons and menu items take the text color automatically.
/// </summary>
public sealed class LucideIcon : Viewbox
{
    private readonly Path _path;

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(string), typeof(LucideIcon),
        new PropertyMetadata(null, (d, _) => ((LucideIcon)d).UpdateGeometry()));

    /// <summary>Inherited text color; used when <see cref="Stroke"/> isn't set.</summary>
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(LucideIcon),
        new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.Inherits,
            (d, _) => ((LucideIcon)d).UpdateStroke()));

    /// <summary>Explicit stroke; overrides the inherited Foreground.</summary>
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(LucideIcon),
        new PropertyMetadata(null, (d, _) => ((LucideIcon)d).UpdateStroke()));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(LucideIcon),
        new PropertyMetadata(16.0, (d, _) => ((LucideIcon)d).UpdateSize()));

    public LucideIcon()
    {
        _path = new Path
        {
            StrokeThickness = 2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            RenderTransformOrigin = new Point(0.5, 0.5),
        };
        UpdateStroke();
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(_path);
        Child = canvas;
        Stretch = Stretch.Uniform;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        Focusable = false;
        IsHitTestVisible = false;
        UpdateSize();
    }

    /// <summary>Icon name from <see cref="Icons"/>, e.g. "globe".</summary>
    public string? Icon { get => (string?)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public Brush? Stroke { get => (Brush?)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    private void UpdateStroke() => _path.Stroke = Stroke ?? Foreground;

    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    /// <summary>The inner path, exposed so callers can rotate it (spinner).</summary>
    public Path Glyph => _path;

    private void UpdateGeometry() => _path.Data = Icon is null ? null : Icons.Get(Icon);

    private void UpdateSize()
    {
        Width = Size;
        Height = Size;
    }
}
