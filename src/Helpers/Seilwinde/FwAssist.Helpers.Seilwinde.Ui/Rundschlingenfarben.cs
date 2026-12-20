using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace FwAssist.Helpers.Seilwinde.Ui;

/// <summary>
/// The colours of DIN EN 1492-2, as a swatch beside the colour's name. A Rundschlinge has the colour
/// it is called by, in the light theme as in the dark one, as a zone of the Dekon-Platz does; the
/// name beside it carries the meaning.
/// </summary>
public static class Rundschlingenfarben
{
    /// <summary>The swatch of a <see cref="Rundschlingenfarbe"/>, nothing for none.</summary>
    public static readonly IValueConverter Swatch =
        new FuncValueConverter<Rundschlingenfarbe?, IBrush?>(farbe => farbe is { } f ? Brush(f) : null);

    private static readonly IImmutableBrush Violett = new ImmutableSolidColorBrush(Color.Parse("#7B3FA0"));
    private static readonly IImmutableBrush Gruen = new ImmutableSolidColorBrush(Color.Parse("#2E9B47"));
    private static readonly IImmutableBrush Gelb = new ImmutableSolidColorBrush(Color.Parse("#F5D000"));
    private static readonly IImmutableBrush Grau = new ImmutableSolidColorBrush(Color.Parse("#8C8C8C"));
    private static readonly IImmutableBrush Rot = new ImmutableSolidColorBrush(Color.Parse("#D32F2F"));
    private static readonly IImmutableBrush Braun = new ImmutableSolidColorBrush(Color.Parse("#8B5A2B"));
    private static readonly IImmutableBrush Blau = new ImmutableSolidColorBrush(Color.Parse("#1E6FD9"));
    private static readonly IImmutableBrush Orange = new ImmutableSolidColorBrush(Color.Parse("#F28C00"));

    /// <summary>The brush of <paramref name="farbe"/>.</summary>
    public static IImmutableBrush Brush(Rundschlingenfarbe farbe) => farbe switch
    {
        Rundschlingenfarbe.Violett => Violett,
        Rundschlingenfarbe.Gruen => Gruen,
        Rundschlingenfarbe.Gelb => Gelb,
        Rundschlingenfarbe.Grau => Grau,
        Rundschlingenfarbe.Rot => Rot,
        Rundschlingenfarbe.Braun => Braun,
        Rundschlingenfarbe.Blau => Blau,
        _ => Orange,
    };
}
