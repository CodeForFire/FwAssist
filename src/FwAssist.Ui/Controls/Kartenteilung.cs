using Avalonia;
using Avalonia.Controls;

namespace FwAssist.Ui.Controls;

/// <summary>
/// The map, its first child, and what belongs to it, the second. On a phone held upright the second
/// lies under the map and takes at most <see cref="AnteilUnten"/> of the page, so the map stays usable
/// at a large font too. On a phone or tablet held sideways, as in a holder in the vehicle, it stands
/// beside the map (#129), no wider than its buttons need, so the map gets the rest, and all
/// of the page while the second is hidden (#337).
/// </summary>
public sealed class Kartenteilung : Panel
{
    private const double AnteilDaneben = 0.5;
    private const double MaxDaneben = 420;

    /// <summary>
    /// The most the second child takes of an upright page's height, two thirds unless set. 1 leaves
    /// the limit to the child itself.
    /// </summary>
    public double AnteilUnten { get; set; } = 0.66;

    /// <summary>Whether a page of this size has the second child beside the map, not under it.</summary>
    public static bool IstQuer(Size size) => size.Width > size.Height;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children is not [var karte, var daneben])
        {
            return base.MeasureOverride(availableSize);
        }

        if (IstQuer(availableSize))
        {
            var breite = BreiteDaneben(availableSize, daneben);
            daneben.Measure(new Size(breite, availableSize.Height));
            karte.Measure(new Size(availableSize.Width - breite, availableSize.Height));
        }
        else
        {
            daneben.Measure(new Size(availableSize.Width, availableSize.Height * AnteilUnten));
            karte.Measure(new Size(availableSize.Width, Math.Max(0, availableSize.Height - daneben.DesiredSize.Height)));
        }

        return new Size(
            double.IsInfinity(availableSize.Width) ? daneben.DesiredSize.Width : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? daneben.DesiredSize.Height : availableSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children is not [var karte, var daneben])
        {
            return base.ArrangeOverride(finalSize);
        }

        if (IstQuer(finalSize))
        {
            var breite = BreiteDaneben(finalSize, daneben);
            karte.Arrange(new Rect(0, 0, finalSize.Width - breite, finalSize.Height));
            daneben.Arrange(new Rect(finalSize.Width - breite, 0, breite, finalSize.Height));
        }
        else
        {
            var hoehe = Math.Min(daneben.DesiredSize.Height, finalSize.Height);
            karte.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height - hoehe));
            daneben.Arrange(new Rect(0, finalSize.Height - hoehe, finalSize.Width, hoehe));
        }

        return finalSize;
    }

    private static double BreiteDaneben(Size size, Control daneben) =>
        daneben.IsVisible ? Math.Min(MaxDaneben, size.Width * AnteilDaneben) : 0;
}
