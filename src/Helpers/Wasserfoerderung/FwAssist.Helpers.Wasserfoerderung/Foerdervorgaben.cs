namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// Every reference value of the Wasserförderung, each with its source (#14).
/// <list type="bullet">
/// <item>[1] Staatliche Feuerwehrschulen Bayern, Fachinformation 03-014 "Wasserförderung über lange
/// Schlauchstrecken", version 5.0 (Feuerwehr-Lernbar Bayern), previously Merkblatt 5.008.</item>
/// <item>[2] Landesfeuerwehrschule Baden-Württemberg, Löschwasserversorgung, F4 Zugführer, February
/// 2026; its F values are credited to Feuerwehr Karlsruhe.</item>
/// <item>[3] Einsatzleiterwiki, "Schläuche", a community source, partly read off diagrams. Its values
/// for A are the more cautious ones of those found.</item>
/// <item>[4] Deutsche Gesetzliche Unfallversicherung, GUV-G 9102, section 10 "Druckschläuche": the
/// Arbeitsdruck to DIN 14811:2008-01 (10.2.2) and the Gebrauchsprüfdruck to DIN 14811-1:1990-01
/// (10.1.2).</item>
/// <item>[5] BRANDSchutz 6/2022, a trade article reprinted in the Fladt/Brändle catalogue, p. 16-17.</item>
/// </list>
/// </summary>
public static class Foerdervorgaben
{
    /// <summary>Pumps to EN 1028-1 are rated at 10 bar ([1], section 2.2).</summary>
    public const decimal AusgangsdruckEn = 10m;

    /// <summary>Older pumps to DIN 14420 are rated at 8 bar ([1], section 2.2).</summary>
    public const decimal AusgangsdruckDin = 8m;

    /// <summary>What has to arrive at the next pump, at least ([1], section 2.2).</summary>
    public const decimal Eingangsdruck = 1.5m;

    /// <summary>
    /// What has to arrive at an open Behälter: [1], section 3.6, asks for no Eingangsdruck there. Our
    /// own choice (#304): it lifts the water over a rim 1.5 m high, at <see cref="MeterJeBar"/>.
    /// </summary>
    public const decimal Restdruck = 0.15m;

    /// <summary>10 m up cost 1 bar, 10 m down gain 1 bar ([1], section 2.4).</summary>
    public const decimal MeterJeBar = 10m;

    /// <summary>One spare pump for every three ([1], section 3.4).</summary>
    public const int PumpenJeReservepumpe = 3;

    /// <summary>Two spare Schläuche for every pump, here for each parallel line ([1], section 3.4).</summary>
    public const int ReserveschlaeucheJePumpe = 2;

    /// <summary>Above this, the Förderstrom of a B line should be split over two ([1], section 2.3).</summary>
    public const int HoechstensJeBLeitung = 1000;

    /// <summary>800 l/min, the most efficient flow in a B line ([1], section 2.3).</summary>
    public const int StandardFoerderstrom = 800;

    public const int HoechstensLeitungen = 4;

    public const string Richtwerte =
        "Richtwerte nach Fachinformation 03-014 der Staatlichen Feuerwehrschulen Bayern. Vor Ort prüfen.";

    public const string Schaltreihe =
        "Gerechnet wird die geschlossene Schaltreihe: jede Pumpe speist die nächste direkt, ohne Behälter dazwischen.";

    public const string SchaltreiheOffen =
        "Gerechnet wird die offene Schaltreihe mit einem Behälter an der Wasserabgabe: Bis zur letzten Pumpe speist jede die nächste direkt, die letzte füllt den Behälter.";

    /// <summary>[1], section 3.6.</summary>
    public const string VorDemBehaelter =
        "Vor dem Behälter Druckbegrenzungsventil und Verteiler einbauen. Zulauf am Verteiler regeln, freien Auslauf vermeiden.";

    private const string Fachinformation = "Fachinformation 03-014, Tabelle 3";

    // The friction is [1], table 3; the litres come from the 75 mm inner diameter of [1], Anlage 2,
    // and match the 88.4 l its Anlage 3 gives for 20 m.
    public static Schlauch B { get; } = new(
        Schlauchart.B,
        75,
        4.42m,
        20,
        16m,
        [new(600, 0.7m), new(800, 1.2m), new(1000, 1.7m), new(1200, 2.4m)],
        Fachinformation);

    // [1] has no friction for A: these are [3]. 110 mm inner diameter, [1], Anlage 2.
    public static Schlauch A { get; } = new(
        Schlauchart.A,
        110,
        9.50m,
        20,
        12m,
        [new(1000, 0.3m), new(1500, 0.6m), new(2000, 1.0m), new(2500, 1.6m), new(3000, 2.3m)],
        "Einsatzleiterwiki, teils aus Diagrammen abgelesen")
    {
        PruefdruckAlt = 8m,
    };

    // [1] has no friction for F: these are [2]. 152 mm inner diameter, [1], Anlage 2, which sets no
    // length for one F-Schlauch ("Keine Festlegung"): 50 m is what [2] describes. [2] has no friction
    // for 1000 and 2000 l/min, so they take the next higher row, which errs towards more pumps. For
    // 4000 l/min the sources disagree, 0.53 bar in [3] and 0.75 in [5]: the more cautious one, and so
    // for 4500 too, where [2] has 0.65, because more water never loses less.
    public static Schlauch F { get; } = new(
        Schlauchart.F,
        150,
        18.15m,
        50,
        12m,
        [new(2500, 0.22m), new(3500, 0.41m), new(4000, 0.75m), new(4500, 0.75m)],
        "Landesfeuerwehrschule Baden-Württemberg, ab 4.000 l/min BRANDSchutz 6/2022")
    {
        IsLaengeAngenommen = true,
        WeitereFoerderstroeme = [1000, 2000],
    };

    public static IReadOnlyList<Schlauch> Schlaeuche { get; } = [B, A, F];

    // [1], table 2.
    private static readonly Pumpentyp[] PumpenEn = [new("FPN 10-1000", 1000), new("FPN 10-2000", 2000), new("FPN 10-3000", 3000)];

    private static readonly Pumpentyp[] PumpenDin = [new("FP 8/8", 800), new("FP 16/8", 1600), new("FP 24/8", 2400)];

    /// <summary>The pumps rated at this Ausgangsdruck, by rising Nennförderstrom.</summary>
    public static IReadOnlyList<Pumpentyp> Pumpen(decimal ausgangsdruck) =>
        ausgangsdruck > AusgangsdruckDin ? PumpenEn : PumpenDin;

    public static Schlauch Von(Schlauchart art) => art switch
    {
        Schlauchart.A => A,
        Schlauchart.F => F,
        _ => B,
    };

    /// <summary>
    /// The values of the Förderstrom on offer for all lines together: those for one line,
    /// and those that give every line one of them.
    /// </summary>
    public static IReadOnlyList<int> Foerderstroeme(Schlauch schlauch, int leitungen)
    {
        ArgumentNullException.ThrowIfNull(schlauch);
        var jeLeitung = schlauch.Reibung.Select(r => r.LiterJeMinute).Concat(schlauch.WeitereFoerderstroeme).ToList();
        return [.. jeLeitung.Concat(jeLeitung.Select(l => l * leitungen)).Distinct().Order()];
    }
}
