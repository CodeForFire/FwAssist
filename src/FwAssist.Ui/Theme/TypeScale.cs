using Avalonia.Controls;
using Avalonia.Styling;

namespace FwAssist.Ui.Theme;

/// <summary>
/// Scales the type ramp of <c>Theme/Tokens.axaml</c> for SCHRIFTGRÖSSE. The tokens keep their
/// MITTEL sizes; the scaled ones are written into a dictionary nearer the controls, the shell
/// view's, which every <c>DynamicResource</c> below it finds first.
/// </summary>
public static class TypeScale
{
    /// <summary>Every step of the ramp. Fluent's own sizes are compiled into its templates, so a
    /// control that would show one gets a step in <c>Theme/Styles.axaml</c> instead.</summary>
    public static IReadOnlyList<string> Keys { get; } =
    [
        "FontSizeTiny",
        "FontSizeSmall",
        "FontSizeLabel",
        "FontSizeBody",
        "FontSizeLine",
        "FontSizeSubtitle",
        "FontSizeHeading",
        "FontSizeLarge",
        "FontSizeDisplay",
        "FontSizeMetric",
        "FontSizeHero",
        "FontSizeGiant",
    ];

    /// <summary>
    /// How much larger than the page a drawing is shown: the scale, but never below 1. The labels
    /// of a drawing stand at fixed places and cannot follow the ramp, so the drawing grows as a
    /// whole (#129).
    /// </summary>
    public const string DrawingZoomKey = "DrawingZoom";

    /// <summary>
    /// No step is scaled below this. SCHRIFTGRÖSSE KLEIN and a small Android font size shrink the
    /// page, but not its smallest text past what can still be read outdoors (#129).
    /// </summary>
    public const double Smallest = 11;

    /// <summary>
    /// <paramref name="size"/> at <paramref name="scale"/>, never below <see cref="Smallest"/>. A
    /// step that is smaller than that to begin with keeps its own size.
    /// </summary>
    public static double Scaled(double size, double scale) =>
        Math.Max(size * scale, Math.Min(size, Smallest));

    /// <summary>
    /// Writes each of <see cref="Keys"/> into <paramref name="target"/>, at its size in
    /// <paramref name="baseline"/> times <paramref name="scale"/>. A key the baseline does not
    /// hold is left out, so it falls through to whatever defines it.
    /// </summary>
    public static void Apply(IResourceDictionary target, IResourceNode baseline, ThemeVariant? theme, double scale)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(baseline);
        var sizes = Keys
            .Select(key => (Key: key, Size: baseline.TryGetResource(key, theme, out var value) ? value as double? : null))
            .Where(step => step.Size.HasValue);
        foreach (var (key, size) in sizes)
        {
            target[key] = Scaled(size.GetValueOrDefault(), scale);
        }

        target[DrawingZoomKey] = Math.Max(1.0, scale);
    }
}
