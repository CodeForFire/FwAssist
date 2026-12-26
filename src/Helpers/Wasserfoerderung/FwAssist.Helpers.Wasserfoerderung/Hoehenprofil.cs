namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// The height along a Schlauchstrecke at every whole metre, to 0.1 m. The planner works on nothing
/// finer, so each figure it shows can be worked through again by hand.
/// </summary>
public sealed class Hoehenprofil
{
    private readonly decimal[] _hoehen;

    private Hoehenprofil(decimal[] hoehen, int ohneHoehe)
    {
        _hoehen = hoehen;
        MeterOhneHoehe = ohneHoehe;
    }

    /// <summary>The whole length, rounded up to full metres.</summary>
    public int Laenge => _hoehen.Length - 1;

    /// <summary>How many of its metres have no measured height at one end or the other.</summary>
    public int MeterOhneHoehe { get; }

    /// <summary>
    /// The profile through <paramref name="punkte"/>, each with its distance from the start in
    /// metres, rising, and its height where it is known. Between two known heights the slope is even;
    /// before the first and after the last it is level, and without any the whole route is.
    /// </summary>
    public static Hoehenprofil Durch(IReadOnlyList<(double Meter, double? Hoehe)> punkte)
    {
        ArgumentNullException.ThrowIfNull(punkte);
        var laenge = punkte.Count == 0 ? 0 : (int)Math.Ceiling(Math.Round(punkte[^1].Meter, 3));
        var ohne = 0.0;
        for (var i = 1; i < punkte.Count; i++)
        {
            if (punkte[i].Hoehe is null || punkte[i - 1].Hoehe is null)
            {
                ohne += punkte[i].Meter - punkte[i - 1].Meter;
            }
        }

        List<(double Meter, double Hoehe)> bekannt =
            [.. punkte.Where(p => p.Hoehe is not null).Select(p => (p.Meter, p.Hoehe.GetValueOrDefault()))];
        var hoehen = new decimal[laenge + 1];
        if (bekannt.Count > 0)
        {
            var naechster = 0;
            for (var m = 0; m <= laenge; m++)
            {
                while (naechster < bekannt.Count && bekannt[naechster].Meter < m)
                {
                    naechster++;
                }

                hoehen[m] = Math.Round((decimal)Zwischen(bekannt, naechster, m), 1, MidpointRounding.AwayFromZero);
            }
        }

        return new Hoehenprofil(hoehen, (int)Math.Ceiling(Math.Round(ohne, 3)));
    }

    /// <summary>How much higher <paramref name="bis"/> lies than <paramref name="von"/>, in metres; negative downhill.</summary>
    public decimal Unterschied(int von, int bis) => _hoehen[bis] - _hoehen[von];

    private static double Zwischen(List<(double Meter, double Hoehe)> bekannt, int naechster, int meter)
    {
        if (naechster == 0)
        {
            return bekannt[0].Hoehe;
        }

        if (naechster == bekannt.Count)
        {
            return bekannt[^1].Hoehe;
        }

        var (a, b) = (bekannt[naechster - 1], bekannt[naechster]);
        return a.Hoehe + ((b.Hoehe - a.Hoehe) * (meter - a.Meter) / (b.Meter - a.Meter));
    }
}
