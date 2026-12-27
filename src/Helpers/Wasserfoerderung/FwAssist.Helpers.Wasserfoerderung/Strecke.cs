using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>The way the hose takes, from the Wasserentnahme to the Wasserabgabe, with its heights.</summary>
public sealed class Strecke
{
    /// <summary>
    /// The heights are read at least this often along the way, in metres: twice the 5 m grid they
    /// come from, so no rise between two bends of a street is missed.
    /// </summary>
    public const double Hoehenabstand = 10;

    private readonly RouteCourse _verlauf;
    private readonly double[] _meter;

    public Strecke(IReadOnlyList<Streckenpunkt> punkte)
    {
        ArgumentNullException.ThrowIfNull(punkte);
        Punkte = punkte;
        Linie = [.. punkte.Select(p => p.Position)];
        _verlauf = new RouteCourse(Linie);
        var meter = new double[punkte.Count];
        var luecken = new List<(double Von, double Bis)>();
        for (var i = 1; i < punkte.Count; i++)
        {
            meter[i] = meter[i - 1] + GeoMath.Metres(Linie[i - 1], Linie[i]);
            if (!punkte[i].NachLuecke)
            {
                continue;
            }

            if (punkte[i - 1].NachLuecke)
            {
                luecken[^1] = (luecken[^1].Von, meter[i]);
            }
            else
            {
                luecken.Add((meter[i - 1], meter[i]));
            }
        }

        _meter = meter;
        Luecken = luecken;
        Profil = Hoehenprofil.Durch([.. punkte.Select((p, i) => (meter[i], p.Hoehe))]);
    }

    public IReadOnlyList<Streckenpunkt> Punkte { get; }

    public IReadOnlyList<GeoPoint> Linie { get; }

    public Hoehenprofil Profil { get; }

    /// <summary>The stretches driven without a position, in metres from the start.</summary>
    public IReadOnlyList<(double Von, double Bis)> Luecken { get; }

    /// <summary>The route through <paramref name="linie"/>, with a height at least every <see cref="Hoehenabstand"/>.</summary>
    public static Strecke Entlang(IReadOnlyList<GeoPoint> linie, Func<GeoPoint, double?> hoehe)
    {
        ArgumentNullException.ThrowIfNull(linie);
        ArgumentNullException.ThrowIfNull(hoehe);
        List<Streckenpunkt> punkte = [new(linie[0], hoehe(linie[0]))];
        foreach (var punkt in linie.Skip(1))
        {
            punkte.AddRange(Zwischenpunkte(punkte[^1].Position, punkt).Select(p => new Streckenpunkt(p, hoehe(p))));
        }

        return new Strecke(punkte);
    }

    /// <summary>The points on the straight line after <paramref name="von"/>, <paramref name="bis"/> included.</summary>
    public static IEnumerable<GeoPoint> Zwischenpunkte(GeoPoint von, GeoPoint bis)
    {
        ArgumentNullException.ThrowIfNull(von);
        ArgumentNullException.ThrowIfNull(bis);
        var teile = Math.Max(1, (int)Math.Ceiling(GeoMath.Metres(von, bis) / Hoehenabstand));
        for (var i = 1; i < teile; i++)
        {
            var t = (double)i / teile;
            yield return new GeoPoint(
                von.Latitude + (t * (bis.Latitude - von.Latitude)),
                von.Longitude + (t * (bis.Longitude - von.Longitude)));
        }

        yield return bis;
    }

    /// <summary>The point <paramref name="meter"/> from the start.</summary>
    public GeoPoint Bei(double meter) => _verlauf.At(meter);

    /// <summary>The height <paramref name="meter"/> from the start, on the slope between the points around it; null where one of them has none.</summary>
    public double? HoeheBei(double meter)
    {
        var i = Array.FindIndex(_meter, m => m >= meter);
        if (i <= 0)
        {
            return i == 0 ? Punkte[0].Hoehe : Punkte[^1].Hoehe;
        }

        return Punkte[i - 1].Hoehe is { } a && Punkte[i].Hoehe is { } b
            ? a + ((b - a) * (meter - _meter[i - 1]) / (_meter[i] - _meter[i - 1]))
            : null;
    }

    /// <summary>Where on the route <paramref name="punkt"/> is nearest, in metres from the start, and how far off it.</summary>
    public (double Meter, double Abstand) Lage(GeoPoint punkt) => _verlauf.Project(punkt);
}
