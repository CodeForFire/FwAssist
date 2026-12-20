using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using FwAssist.Core.Map;

namespace FwAssist.Ui.Map;

/// <summary>
/// Draws a route as a line over a <see cref="MapCanvasControl"/> showing the same
/// <see cref="Center"/>, <see cref="Zoom"/> and <see cref="Rotation"/>, such as the Schlauchweg
/// from the Einsatzstelle to a hydrant. It belongs to the map, so it keeps its colours in the
/// light and the dark theme, as the map's own marks do: a violet dashed line, which no street, river
/// or mark of the map is, on a white casing that holds it apart from whatever lies under it.
/// Taps go through it to the map.
/// </summary>
public sealed class MapRouteLine : Control
{
    /// <summary>The width of the violet line, in dp; the casing is twice as wide.</summary>
    public const double LineWidth = 5;

    public static readonly StyledProperty<IReadOnlyList<GeoPoint>?> PointsProperty =
        AvaloniaProperty.Register<MapRouteLine, IReadOnlyList<GeoPoint>?>(nameof(Points));

    public static readonly StyledProperty<GeoPoint?> CenterProperty =
        AvaloniaProperty.Register<MapRouteLine, GeoPoint?>(nameof(Center));

    public static readonly StyledProperty<int> ZoomProperty =
        AvaloniaProperty.Register<MapRouteLine, int>(nameof(Zoom), defaultValue: 13);

    public static readonly StyledProperty<double> RotationProperty =
        AvaloniaProperty.Register<MapRouteLine, double>(nameof(Rotation));

    private static readonly IPen Casing = new ImmutablePen(
        new ImmutableSolidColorBrush(Colors.White), LineWidth * 2, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);

    private static readonly IPen Line = new ImmutablePen(
        new ImmutableSolidColorBrush(Color.FromRgb(0x6A, 0x1B, 0x9A)),
        LineWidth,
        new ImmutableDashStyle(new AvaloniaList<double> { 3, 1.6 }, 0),
        PenLineCap.Flat,
        PenLineJoin.Round);

    static MapRouteLine()
    {
        AffectsRender<MapRouteLine>(PointsProperty, CenterProperty, ZoomProperty, RotationProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<MapRouteLine>(false);
        ClipToBoundsProperty.OverrideDefaultValue<MapRouteLine>(true);
    }

    public IReadOnlyList<GeoPoint>? Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public GeoPoint? Center
    {
        get => GetValue(CenterProperty);
        set => SetValue(CenterProperty, value);
    }

    public int Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public double Rotation
    {
        get => GetValue(RotationProperty);
        set => SetValue(RotationProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Points is not { Count: > 1 } points || Center is not { } center)
        {
            return;
        }

        var size = Bounds.Size;
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            g.BeginFigure(MapDrawing.ToScreen(center, Zoom, size, points[0], Rotation), isFilled: false);
            for (var i = 1; i < points.Count; i++)
            {
                g.LineTo(MapDrawing.ToScreen(center, Zoom, size, points[i], Rotation));
            }

            g.EndFigure(isClosed: false);
        }

        context.DrawGeometry(null, Casing, geometry);
        context.DrawGeometry(null, Line, geometry);
    }
}
