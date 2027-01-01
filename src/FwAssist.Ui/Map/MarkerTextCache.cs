using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace FwAssist.Ui.Map;

/// <summary>
/// The laid-out texts of the water points' markers, kept from one frame to the next: a pinch draws
/// every flag on the screen again at each step, and laying the texts out was most of what that cost
/// (#307). A <see cref="TextLayout"/>, not a <see cref="FormattedText"/>, which lays its text out
/// again each time it is drawn.
/// </summary>
/// <remarks>
/// Deliberately not <see cref="IDisposable"/>, like <see cref="MapTileCache"/>: its owner is a
/// control, which releases it through <see cref="Clear"/> when it leaves the visual tree.
/// </remarks>
public sealed class MarkerTextCache
{
    /// <summary>Far more than one screen shows, since most flags say one of a few DN.</summary>
    public const int Capacity = 512;

    private readonly Dictionary<(string Text, double Size, IImmutableBrush Ink, Typeface Typeface), TextLayout> _layouts = new();

    /// <summary>How many texts are kept.</summary>
    public int Count => _layouts.Count;

    /// <summary>The laid-out <paramref name="text"/>, shared by every marker that shows it. It stays the cache's to release.</summary>
    public TextLayout Get(string text, double size, IImmutableBrush ink, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(ink);
        var key = (text, size, ink, typeface);
        if (!_layouts.TryGetValue(key, out var layout))
        {
            layout = new TextLayout(text, typeface, size, ink);
            _layouts[key] = layout;
        }

        return layout;
    }

    /// <summary>
    /// Starts over once <see cref="Capacity"/> is passed, so the names met on a long way across the
    /// map do not pile up. Called before a frame is laid out, never within one, whose markers still
    /// hold their texts.
    /// </summary>
    public void Trim()
    {
        if (_layouts.Count > Capacity)
        {
            Clear();
        }
    }

    public void Clear()
    {
        foreach (var layout in _layouts.Values)
        {
            layout.Dispose();
        }

        _layouts.Clear();
    }
}
