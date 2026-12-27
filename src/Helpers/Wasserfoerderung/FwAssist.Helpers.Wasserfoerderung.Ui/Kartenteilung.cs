using Avalonia;
using Avalonia.Controls;

namespace FwAssist.Helpers.Wasserfoerderung.Ui;

/// <summary>
/// The map, its first child, and what belongs to it, the second. On a phone held upright the second
/// lies under the map and takes at most two thirds of the page, so the map stays usable at a large
/// font too. On a phone held sideways, as in a holder in the vehicle, it stands beside the map (#129).
/// </summary>
public sealed class Kartenteilung : Panel
{
    private const double AnteilUnten = 0.66;
    private const double AnteilDaneben = 0.5;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children is not [var karte, var daneben])
        {
            return base.MeasureOverride(availableSize);
        }

        if (IstQuer(availableSize))
        {
            var breite = availableSize.Width * AnteilDaneben;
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
            var breite = finalSize.Width * AnteilDaneben;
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

    private static bool IstQuer(Size size) => size.Width > size.Height;
}
