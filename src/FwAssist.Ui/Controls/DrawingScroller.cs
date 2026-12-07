using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace FwAssist.Ui.Controls;

/// <summary>
/// Shows drawings whose labels stand at fixed places and so cannot grow on their own. The content
/// is as wide as the page, at most <see cref="FitWidth"/>, times <see cref="Zoom"/>: at 1 it fits,
/// above that it is larger than the page and scrolls sideways (#129).
/// </summary>
public sealed class DrawingScroller : ScrollViewer
{
    public static readonly StyledProperty<double> ZoomProperty =
        AvaloniaProperty.Register<DrawingScroller, double>(nameof(Zoom), 1.0);

    public static readonly StyledProperty<double> FitWidthProperty =
        AvaloniaProperty.Register<DrawingScroller, double>(nameof(FitWidth), double.PositiveInfinity);

    static DrawingScroller()
    {
        AffectsMeasure<DrawingScroller>(ZoomProperty, FitWidthProperty);
    }

    /// <summary>What the fitted width is multiplied by. Below 1 counts as 1.</summary>
    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <summary>The widest the content gets at a <see cref="Zoom"/> of 1.</summary>
    public double FitWidth
    {
        get => GetValue(FitWidthProperty);
        set => SetValue(FitWidthProperty, value);
    }

    // The theme styles a ScrollViewer by its own type.
    protected override Type StyleKeyOverride => typeof(ScrollViewer);

    protected override Size MeasureOverride(Size availableSize)
    {
        // A ScrollViewer that scrolls sideways offers its content any width, so the width the
        // drawings fit into has to be given to them here.
        if (Content is Layoutable content && double.IsFinite(availableSize.Width))
        {
            content.Width = Math.Min(availableSize.Width, FitWidth) * Math.Max(1.0, Zoom);
        }

        return base.MeasureOverride(availableSize);
    }
}
