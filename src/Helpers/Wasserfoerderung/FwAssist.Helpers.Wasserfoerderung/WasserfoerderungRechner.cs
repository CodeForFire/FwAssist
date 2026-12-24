namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// Wasserförderung über lange Schlauchstrecken (#14): what a B-Leitung loses on its way, how far one
/// pump pushes the water and how many pumps the Förderstrecke takes. Every reference value is from
/// <see cref="Quelle"/>, and the page it stands on is named where the value is.
/// <para>
/// The Höhenunterschied is taken as spread evenly over the Förderstrecke: the Rechner knows two
/// numbers, not the profile. The results are therefore Richtwerte.
/// </para>
/// <para>
/// Rounding always errs towards more pumps: a loss rounds up, the Pumpenabstand rounds down to whole
/// B-Schläuche, the number of pumps rounds up. Each step starts from the rounded result of the one
/// before, so every figure can be worked through by hand from the figures on screen (#103).
/// </para>
/// </summary>
public static class WasserfoerderungRechner
{
    /// <summary>Where every reference value here comes from.</summary>
    public const string Quelle =
        "Staatliche Feuerwehrschulen Bayerns, Fachinformation 03-014 "
        + "„Wasserförderung über lange Schlauchstrecken“, Version 5.0";

    /// <summary>The Eingangsdruck a Verstärkerpumpe needs at least, in bar (<see cref="Quelle"/>, S. 9).</summary>
    public const decimal MindestEingangsdruckBar = 1.5m;

    /// <summary>
    /// The Reserve the Rechner starts with, in bar: held back at every pump on top of the
    /// Eingangsdruck. This is the app's own assumption and not from <see cref="Quelle"/>, which
    /// names no margin beyond the Mindesteingangsdruck. The user can change it on screen.
    /// </summary>
    public const decimal ReserveBar = 0.5m;

    /// <summary>Metres of Steigung that cost 1 bar, and of Gefälle that give 1 bar (<see cref="Quelle"/>, S. 11).</summary>
    public const decimal MeterJeBar = 10m;

    /// <summary>The length the Reibungsverlust of <see cref="Reibungswerte"/> is given for, in metres.</summary>
    public const decimal BezugslaengeMeter = 100m;

    /// <summary>The length of one B-Druckschlauch, in metres: a pump stands where a Schlauch ends.</summary>
    public const decimal SchlauchlaengeMeter = 20m;

    // A repeating decimal lands just beside the true value, and a ceiling would turn 3.00000001 pumps
    // into 4. Six places are far finer than anything shown and far coarser than that noise.
    internal const int NoiseDecimals = 6;

    private const decimal Hundertstel = 100m;

    /// <summary>
    /// The Reibungsverlust of a gummierter B-Druckschlauch, in bar per 100 m, by Förderstrom
    /// (<see cref="Quelle"/>, Tabelle 3, S. 11), in rising order.
    /// </summary>
    public static IReadOnlyList<Reibungswert> Reibungswerte { get; } =
    [
        new(600m, 0.7m),
        new(800m, 1.2m),
        new(1000m, 1.7m),
        new(1200m, 2.4m),
    ];

    /// <summary>The largest Förderstrom the table knows, in l/min.</summary>
    public static decimal MaxFoerderstrom => Reibungswerte[^1].LiterJeMinute;

    /// <summary>
    /// The table's value for a Förderstrom. One between two rows takes the higher row, one below the
    /// first row takes the first: the loss is never taken smaller than the table gives it.
    /// <see langword="null"/> above <see cref="MaxFoerderstrom"/>, where the table ends.
    /// </summary>
    public static Reibungswert? Reibung(decimal foerderstromLiterJeMinute) =>
        Reibungswerte.FirstOrDefault(r => r.LiterJeMinute >= foerderstromLiterJeMinute);

    /// <summary>The whole calculation. <see langword="null"/> above <see cref="MaxFoerderstrom"/>.</summary>
    public static FoerderErgebnis? Foerderstrecke(
        decimal streckeMeter,
        decimal steigungMeter,
        decimal gefaelleMeter,
        decimal foerderstromLiterJeMinute,
        decimal ausgangsdruckBar,
        decimal reserveBar)
    {
        if (Reibung(foerderstromLiterJeMinute) is not { } reibung)
        {
            return null;
        }

        var reibungBar = Reibungsverlust(streckeMeter, reibung.BarJe100Meter);
        var hoeheBar = Hoehendruck(steigungMeter, gefaelleMeter);
        var druckverlust = reibungBar + hoeheBar;
        var verfuegbar = Verfuegbar(ausgangsdruckBar, reserveBar);
        var abstand = Pumpenabstand(streckeMeter, druckverlust, verfuegbar);

        return new FoerderErgebnis(
            reibung,
            reibungBar,
            hoeheBar,
            druckverlust,
            verfuegbar,
            abstand,
            abstand is { } a ? Pumpen(streckeMeter, a) : null);
    }

    /// <summary>What the Reibung takes over the whole Förderstrecke, in bar, rounded up to 0,01.</summary>
    public static decimal Reibungsverlust(decimal streckeMeter, decimal barJe100Meter) =>
        RoundUp(streckeMeter / BezugslaengeMeter * barJe100Meter * Hundertstel) / Hundertstel;

    /// <summary>
    /// What the Höhenunterschied takes, in bar, rounded up to 0,01: Steigung costs, Gefälle gives
    /// back, so the result is negative where the Förderstrecke ends lower than it starts.
    /// </summary>
    public static decimal Hoehendruck(decimal steigungMeter, decimal gefaelleMeter) =>
        RoundUp((steigungMeter - gefaelleMeter) / MeterJeBar * Hundertstel) / Hundertstel;

    /// <summary>
    /// What a pump has for the way to the next one, in bar: its Ausgangsdruck less the Eingangsdruck
    /// the next one needs and less the Reserve that is held back.
    /// </summary>
    public static decimal Verfuegbar(decimal ausgangsdruckBar, decimal reserveBar) =>
        ausgangsdruckBar - MindestEingangsdruckBar - reserveBar;

    /// <summary>
    /// How far one pump pushes the water, in metres, rounded down to whole B-Schläuche. A loss the
    /// first pump covers alone gives the whole Förderstrecke. <see langword="null"/> where not even
    /// one Schlauch is covered: the way is too steep to pump up.
    /// </summary>
    public static decimal? Pumpenabstand(decimal streckeMeter, decimal druckverlustBar, decimal verfuegbarBar)
    {
        if (druckverlustBar <= verfuegbarBar)
        {
            return streckeMeter;
        }

        var abstand = RoundDown(verfuegbarBar / druckverlustBar * streckeMeter / SchlauchlaengeMeter) * SchlauchlaengeMeter;
        return abstand >= SchlauchlaengeMeter ? abstand : null;
    }

    /// <summary>
    /// The pumps that push the water along the Förderstrecke, the one at the Wasserentnahme
    /// included, rounded up. The pump at the Einsatzstelle is not one of them.
    /// </summary>
    public static int Pumpen(decimal streckeMeter, decimal abstandMeter) =>
        (int)RoundUp(streckeMeter / abstandMeter);

    private static decimal RoundUp(decimal value) => Math.Ceiling(Math.Round(value, NoiseDecimals));

    private static decimal RoundDown(decimal value) => Math.Floor(Math.Round(value, NoiseDecimals));
}

/// <summary>One row of the table: what 100 m of B-Schlauch lose at a Förderstrom.</summary>
public sealed record Reibungswert(decimal LiterJeMinute, decimal BarJe100Meter);

/// <summary>
/// What a Förderstrecke takes. Pressures are in hundredths of a bar. <see cref="AbstandMeter"/> and
/// <see cref="Pumpen"/> are <see langword="null"/> where the way is too steep to pump up.
/// </summary>
public sealed record FoerderErgebnis(
    Reibungswert Reibung,
    decimal ReibungBar,
    decimal HoeheBar,
    decimal DruckverlustBar,
    decimal VerfuegbarBar,
    decimal? AbstandMeter,
    int? Pumpen);
