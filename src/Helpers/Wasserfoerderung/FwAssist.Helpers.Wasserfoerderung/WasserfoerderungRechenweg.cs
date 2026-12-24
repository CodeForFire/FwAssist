using FwAssist.Core;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// How the Wasserförderung gets to its results, one German line per step, for the screen (#103).
/// Each line shows the rule. A value the user has entered takes the place of its name, and once a
/// step has all it needs, the line ends in that step's result. Every result comes from
/// <see cref="WasserfoerderungRechner"/>, so the text cannot drift from the arithmetic.
/// </summary>
public static class WasserfoerderungRechenweg
{
    /// <summary>Which way every result is rounded.</summary>
    public const string SichereSeite =
        "Zur sicheren Seite gerechnet: Verluste werden aufgerundet, der Pumpenabstand wird abgerundet.";

    private const string Aufgerundet = ", aufgerundet";

    private static readonly string Bezugslaenge = Meter(WasserfoerderungRechner.BezugslaengeMeter);

    private static readonly string Schlauchlaenge = Meter(WasserfoerderungRechner.SchlauchlaengeMeter);

    private static readonly string JeBar = $"{Meter(WasserfoerderungRechner.MeterJeBar)} je bar";

    private static readonly string Eingangsdruck = Druck(WasserfoerderungRechner.MindestEingangsdruckBar);

    /// <summary>The table the Reibung is read from, in one line.</summary>
    public static string Tabelle { get; } =
        $"Reibung je {Bezugslaenge} B-Schlauch: "
        + string.Join(", ", WasserfoerderungRechner.Reibungswerte.Select(r => $"{LiterJeMinute(r.LiterJeMinute)} {Druck(r.BarJe100Meter)}"))
        + ". Dazwischen gilt der höhere Wert.";

    /// <summary>
    /// The steps. A value that is <see langword="null"/> has not been entered, or is not valid, and
    /// its name stands in its place. An empty Steigung, Gefälle or Reserve is 0 by the time it arrives here.
    /// </summary>
    public static IReadOnlyList<string> Foerderstrecke(
        decimal? streckeMeter,
        decimal? steigungMeter,
        decimal? gefaelleMeter,
        decimal? foerderstromLiterJeMinute,
        decimal? ausgangsdruckBar,
        decimal? reserveBar)
    {
        var reibung = foerderstromLiterJeMinute is { } q ? WasserfoerderungRechner.Reibung(q) : null;
        decimal? reibungBar = streckeMeter is { } s && reibung is not null
            ? WasserfoerderungRechner.Reibungsverlust(s, reibung.BarJe100Meter)
            : null;
        decimal? hoeheBar = steigungMeter is { } auf && gefaelleMeter is { } ab
            ? WasserfoerderungRechner.Hoehendruck(auf, ab)
            : null;
        decimal? druckverlust = reibungBar + hoeheBar;
        decimal? verfuegbar = ausgangsdruckBar is { } a && reserveBar is { } r
            ? WasserfoerderungRechner.Verfuegbar(a, r)
            : null;
        decimal? abstand = streckeMeter is { } s2 && druckverlust is { } v && verfuegbar is { } p
            ? WasserfoerderungRechner.Pumpenabstand(s2, v, p)
            : null;

        return
        [
            Tabelle,
            Reibung(streckeMeter, reibung, reibungBar),
            Hoehe(steigungMeter, gefaelleMeter, hoeheBar),
            Verlust(reibungBar, hoeheBar),
            $"Verfügbar je Pumpe: {Term(ausgangsdruckBar, "Ausgangsdruck", x => $"{Druck(x)} Ausgangsdruck")} "
                + $"− {Eingangsdruck} Eingangsdruck der nächsten Pumpe "
                + $"− {Term(reserveBar, "Reserve", x => $"{Druck(x)} Reserve")}"
                + (verfuegbar is { } frei ? $" = {Druck(frei)}." : "."),
            Abstand(streckeMeter, druckverlust, verfuegbar, abstand),
            Pumpen(streckeMeter, abstand),
            SichereSeite,
        ];
    }

    private static string Reibung(decimal? streckeMeter, Reibungswert? reibung, decimal? reibungBar)
    {
        var zeile = $"Reibung: {Term(streckeMeter, "Förderstrecke", Meter)} ÷ {Bezugslaenge} "
            + $"× {(reibung is null ? "Wert der Tabelle" : Druck(reibung.BarJe100Meter))}";
        return reibungBar is { } bar && streckeMeter is { } s && reibung is not null
            ? $"{zeile} = {Bar(bar)}"
                + $"{Gerundet(s / WasserfoerderungRechner.BezugslaengeMeter * reibung.BarJe100Meter, bar)}."
            : $"{zeile}{Aufgerundet} auf 0,01 bar.";
    }

    private static string Hoehe(decimal? steigungMeter, decimal? gefaelleMeter, decimal? hoeheBar)
    {
        var zeile = $"Höhe: ({Term(steigungMeter, "Steigung", x => $"{Meter(x)} Steigung")} "
            + $"− {Term(gefaelleMeter, "Gefälle", x => $"{Meter(x)} Gefälle")}) ÷ {JeBar}";
        return hoeheBar is { } bar && steigungMeter is { } auf && gefaelleMeter is { } ab
            ? $"{zeile} = {Bar(bar)}{Gerundet((auf - ab) / WasserfoerderungRechner.MeterJeBar, bar)}."
            : $"{zeile}{Aufgerundet} auf 0,01 bar.";
    }

    /// <summary>"15,12 bar + 4,32 bar = 19,44 bar", or with a minus where the Gefälle gives pressure back.</summary>
    private static string Verlust(decimal? reibungBar, decimal? hoeheBar)
    {
        if (reibungBar is not { } reibung || hoeheBar is not { } hoehe)
        {
            return $"Druckverlust: {Term(reibungBar, "Reibung", Bar)} + {Term(hoeheBar, "Höhe", Bar)}.";
        }

        var rechnung = hoehe < 0 ? $"{Bar(reibung)} − {Bar(-hoehe)}" : $"{Bar(reibung)} + {Bar(hoehe)}";
        return $"Druckverlust: {rechnung} = {Bar(reibung + hoehe)}.";
    }

    private static string Abstand(decimal? streckeMeter, decimal? druckverlust, decimal? verfuegbar, decimal? abstand)
    {
        if (streckeMeter is { } s && druckverlust is { } v && verfuegbar is { } p)
        {
            if (v <= p)
            {
                return $"Pumpenabstand: {Bar(v)} Druckverlust sind nicht mehr als {Druck(p)} verfügbar. "
                    + $"Eine Pumpe schafft die ganze Förderstrecke von {Meter(s)}.";
            }

            return abstand is { } a
                ? $"Pumpenabstand: {Druck(p)} ÷ {Bar(v)} × {Meter(s)} = {Meter(a)}, "
                    + $"abgerundet auf ganze B-Schläuche von {Schlauchlaenge}."
                : $"Pumpenabstand: {Druck(p)} ÷ {Bar(v)} × {Meter(s)} ergibt weniger als einen B-Schlauch von {Schlauchlaenge}.";
        }

        return $"Pumpenabstand: {Term(verfuegbar, "verfügbarer Druck", Druck)} ÷ {Term(druckverlust, "Druckverlust", Bar)} "
            + $"× {Term(streckeMeter, "Förderstrecke", Meter)}, abgerundet auf ganze B-Schläuche von {Schlauchlaenge}.";
    }

    private static string Pumpen(decimal? streckeMeter, decimal? abstand)
    {
        var zeile = $"Pumpen: {Term(streckeMeter, "Förderstrecke", Meter)} ÷ {Term(abstand, "Pumpenabstand", Meter)}";
        if (streckeMeter is not { } s || abstand is not { } a)
        {
            return $"{zeile}{Aufgerundet} auf ganze Pumpen.";
        }

        var pumpen = WasserfoerderungRechner.Pumpen(s, a);
        return $"{zeile} = {Formatting.Number(pumpen)}{Gerundet(s / a, pumpen)}.";
    }

    /// <summary>The value where it is known, its name where not.</summary>
    private static string Term(decimal? value, string name, Func<decimal, string> format) =>
        value is { } v ? format(v) : name;

    /// <summary>
    /// The note that a step was rounded. The noise a repeating decimal leaves is not rounding: it is
    /// dropped the way <see cref="WasserfoerderungRechner"/> drops it.
    /// </summary>
    private static string Gerundet(decimal exakt, decimal gerundet) =>
        Math.Round(exakt, WasserfoerderungRechner.NoiseDecimals) == gerundet ? string.Empty : Aufgerundet;

    /// <summary>A calculated pressure, always in hundredths: "19,44 bar".</summary>
    internal static string Bar(decimal value) => $"{Formatting.Number(value, 2)} bar";

    internal static string Meter(decimal value) => $"{Wie(value)} m";

    /// <summary>A pressure as given, by the user or the source: "8 bar", "1,5 bar".</summary>
    private static string Druck(decimal value) => $"{Wie(value)} bar";

    private static string LiterJeMinute(decimal value) => $"{Wie(value)} l/min";

    /// <summary>A number with as many decimals as it was written with: "3", "0,5", "2,5".</summary>
    private static string Wie(decimal value) => Formatting.Number(value, value.Scale);
}
