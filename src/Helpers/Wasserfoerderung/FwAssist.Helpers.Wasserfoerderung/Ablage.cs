using System.Globalization;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// How points and pumps are kept as text in the device-only settings. A damaged part reads as
/// null, so the page opens empty instead of with a route that is not the user's.
/// </summary>
internal static class Ablage
{
    public static string Punkt(GeoPoint punkt) =>
        string.Create(CultureInfo.InvariantCulture, $"{punkt.Latitude:F7},{punkt.Longitude:F7}");

    public static GeoPoint? LiesPunkt(string text)
    {
        var teile = text.Split(',');
        return teile.Length == 2 && Zahl(teile[0]) is { } breite && Zahl(teile[1]) is { } laenge
            ? GeoPoint.TryCreate(breite, laenge)
            : null;
    }

    public static string Punkte(IEnumerable<Streckenpunkt> punkte) => string.Join(';', punkte.Select(p =>
        string.Create(CultureInfo.InvariantCulture, $"{Punkt(p.Position)},{(p.Hoehe is { } h ? h.ToString("F2", CultureInfo.InvariantCulture) : string.Empty)}{(p.NachLuecke ? ",L" : string.Empty)}")));

    public static IReadOnlyList<Streckenpunkt>? LiesPunkte(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var punkte = new List<Streckenpunkt>();
        foreach (var teile in text.Split(';').Select(t => t.Split(',')))
        {
            if (teile.Length < 3 || Zahl(teile[0]) is not { } breite || Zahl(teile[1]) is not { } laenge
                || GeoPoint.TryCreate(breite, laenge) is not { } position)
            {
                return null;
            }

            punkte.Add(new Streckenpunkt(position, Zahl(teile[2]), teile.Length > 3));
        }

        return punkte;
    }

    public static string Meter(IEnumerable<int> meter) => string.Join(',', meter.Select(m => m.ToString(CultureInfo.InvariantCulture)));

    public static IReadOnlyList<int> LiesMeter(string text) =>
        [.. text.Split(',').Select(t => int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var m) ? m : 0).Where(m => m > 0)];

    private static double? Zahl(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var zahl) && double.IsFinite(zahl) ? zahl : null;
}
