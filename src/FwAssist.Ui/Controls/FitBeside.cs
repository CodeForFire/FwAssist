using Avalonia;
using Avalonia.Controls;

namespace FwAssist.Ui.Controls;

/// <summary>
/// A text and something beside it, an icon before it or a switch after it, side by side while the
/// longest word of the text still fits next to the other, and the one above the other once it does
/// not: at large text on a narrow phone, "Buchstabieralphabet" gets the whole width instead of
/// breaking into "Buchstabieralphab" and "et" beside the icon of its tile (#252). It holds two
/// children, in the order they are read; <see cref="TextFirst"/> says which of them is the text.
/// </summary>
public sealed class FitBeside : Panel
{
    public static readonly StyledProperty<bool> TextFirstProperty =
        AvaloniaProperty.Register<FitBeside, bool>(nameof(TextFirst));

    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<FitBeside, double>(nameof(Spacing));

    private bool _beside = true;

    static FitBeside()
    {
        AffectsMeasure<FitBeside>(TextFirstProperty, SpacingProperty);
    }

    /// <summary>Whether the first child is the text and the second the one beside it, as a switch is.</summary>
    public bool TextFirst
    {
        get => GetValue(TextFirstProperty);
        set => SetValue(TextFirstProperty, value);
    }

    /// <summary>The gap between the two, across or down.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>Whether the last measure put the two side by side.</summary>
    public bool IsBeside => _beside;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Pair() is not var (text, other))
        {
            return base.MeasureOverride(availableSize);
        }

        other.Measure(Size.Infinity);
        var otherWidth = other.DesiredSize.Width + Spacing;
        _beside = double.IsInfinity(availableSize.Width)
            || otherWidth + TabGrid.NarrowestWidth(text) <= availableSize.Width;

        if (_beside)
        {
            text.Measure(new Size(Math.Max(0, availableSize.Width - otherWidth), double.PositiveInfinity));
            var width = text.DesiredSize.Width + otherWidth;
            return new Size(
                double.IsInfinity(availableSize.Width) ? width : availableSize.Width,
                Math.Max(text.DesiredSize.Height, other.DesiredSize.Height));
        }

        text.Measure(new Size(availableSize.Width, double.PositiveInfinity));
        return new Size(availableSize.Width, text.DesiredSize.Height + Spacing + other.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Pair() is not var (text, other))
        {
            return base.ArrangeOverride(finalSize);
        }

        var first = TextFirst ? text : other;
        var second = TextFirst ? other : text;
        if (_beside)
        {
            var otherWidth = other.DesiredSize.Width;
            var textWidth = Math.Max(0, finalSize.Width - otherWidth - Spacing);
            var firstWidth = TextFirst ? textWidth : otherWidth;
            first.Arrange(new Rect(0, 0, firstWidth, finalSize.Height));
            second.Arrange(new Rect(firstWidth + Spacing, 0, Math.Max(0, finalSize.Width - firstWidth - Spacing), finalSize.Height));
            return finalSize;
        }

        var firstHeight = first.DesiredSize.Height;
        first.Arrange(new Rect(0, 0, finalSize.Width, firstHeight));
        second.Arrange(new Rect(0, firstHeight + Spacing, finalSize.Width, Math.Max(0, finalSize.Height - firstHeight - Spacing)));
        return finalSize;
    }

    // The text and the one beside it, or null unless there are exactly two visible children.
    private (Control Text, Control Other)? Pair()
    {
        var visible = Children.Where(c => c.IsVisible).ToList();
        if (visible.Count != 2)
        {
            return null;
        }

        return TextFirst ? (visible[0], visible[1]) : (visible[1], visible[0]);
    }
}
