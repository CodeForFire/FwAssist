using Avalonia;
using Avalonia.Controls;

namespace FwAssist.Ui.Controls;

/// <summary>
/// A one-row <see cref="Grid"/> whose texts stand on one baseline: that of the last text, which
/// stays where the grid puts it. A grid aligns boxes, and the display font has its baseline further
/// down in its box than the body font, so a key in the one font sits lower than the text beside it
/// in the other (#281). Measured from each text's own layout, so it holds at every text size.
/// </summary>
public sealed class BaselineGrid : Grid
{
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var size = base.ArrangeOverride(arrangeSize);
        var texts = Children.OfType<TextBlock>().Where(t => t.IsVisible).ToList();
        if (texts.Count > 1)
        {
            var baseline = BaselineOf(texts[^1]);
            foreach (var text in texts.SkipLast(1))
            {
                text.Arrange(text.Bounds.Translate(new Vector(0, baseline - BaselineOf(text))));
            }
        }

        return size;
    }

    private static double BaselineOf(TextBlock text) => text.Bounds.Y + text.TextLayout.Baseline;
}
