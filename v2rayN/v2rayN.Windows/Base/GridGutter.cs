using System.Windows.Controls;

namespace v2rayN.Base;

/// <summary>
/// Figma tables have 12px side padding, but row backgrounds run edge to edge. Two 12px empty
/// columns give that without breaking star-sized columns or the hover/selected backgrounds.
/// </summary>
public static class GridGutter
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(GridGutter), new PropertyMetadata(false, OnChanged));

    public static bool GetEnabled(DependencyObject d) => (bool)d.GetValue(EnabledProperty);

    public static void SetEnabled(DependencyObject d, bool value) => d.SetValue(EnabledProperty, value);

    public static bool IsGutter(DataGridColumn? c) => c?.Header is "​";

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DataGrid grid && e.NewValue is true)
        {
            grid.Loaded += (_, _) => Add(grid);
        }
    }

    private static void Add(DataGrid grid)
    {
        if (grid.Columns.Count == 0 || IsGutter(grid.Columns[0]))
        {
            return;
        }
        grid.Columns.Insert(0, Make());
        grid.Columns.Add(Make());
        grid.FrozenColumnCount = 0;
    }

    private static DataGridTemplateColumn Make() => new()
    {
        Header = "​",
        Width = new DataGridLength(12),
        MinWidth = 12,
        CanUserResize = false,
        CanUserReorder = false,
        CanUserSort = false,
        IsReadOnly = true,
    };
}
