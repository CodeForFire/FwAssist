namespace FwAssist.Helpers.Seilwinde;

/// <summary>
/// The Seilwinde arithmetic, in t, Grad and kN (#17). Each step starts from the rounded figure the
/// screen shows, so every line of the Rechenweg can be recomputed by hand. A force the load needs
/// rounds up to 0,1 kN; what a device delivers rounds down, as Schaummittel rounds its Vorräte down.
/// Both round to <see cref="NoiseDecimals"/> first, so a sine that lands a hair above a tenth does
/// not push the figure up a whole tenth.
/// </summary>
public static class SeilwindeRechner
{
    internal const int NoiseDecimals = 6;

    /// <summary>The weight's force: t × 10 kN/t, rounded up to 0,1 kN.</summary>
    public static decimal Gewichtskraft(decimal tonnen) => RoundUp(tonnen * Seilwindevorgaben.KilonewtonJeTonne);

    /// <summary>Roll- or Gleitwiderstand: the full Gewichtskraft × the Faktor, rounded up.</summary>
    public static decimal Widerstand(decimal gewichtskraft, decimal faktor) => RoundUp(gewichtskraft * faktor);

    /// <summary>
    /// The Hangabtriebskraft: Gewichtskraft × sin(Neigung), rounded up. The Widerstand keeps the full
    /// Gewichtskraft instead of × cos(Neigung), which is on the safe side.
    /// </summary>
    public static decimal Neigung(decimal gewichtskraft, decimal grad)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(grad);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(grad, 90m);
        var sinus = (decimal)Math.Sin((double)grad * Math.PI / 180d);
        return RoundUp(gewichtskraft * sinus);
    }

    /// <summary>What <paramref name="straenge"/> strands make of one strand, with 10 % lost per Rolle.</summary>
    public static decimal Uebersetzung(int straenge)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(straenge, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(straenge, Seilwindevorgaben.MaxStraenge);
        var faktor = (decimal)straenge;
        for (var rolle = 1; rolle < straenge; rolle++)
        {
            faktor *= Seilwindevorgaben.WirkungsgradJeRolle;
        }

        return faktor;
    }

    /// <summary>What a device delivers at the Last over <paramref name="straenge"/> strands, rounded down.</summary>
    public static decimal Leistung(decimal nennzugkraft, int straenge) =>
        RoundDown(nennzugkraft * Uebersetzung(straenge));

    /// <summary>The force in the Seil at the device, rounded up.</summary>
    public static decimal Seilkraft(decimal zugkraft, int straenge) => RoundUp(zugkraft / Uebersetzung(straenge));

    /// <summary>The Bergetabelle's Faustwert for righting a vehicle from its side, rounded up.</summary>
    public static decimal Aufrichten(decimal gewichtskraft) =>
        RoundUp(gewichtskraft * Seilwindevorgaben.AufrichtenAnteil);

    /// <summary>The Tragfähigkeit a force asks for: kN ÷ 9,81 kN/t, rounded up to 0,1 t.</summary>
    public static decimal Tragfaehigkeit(decimal kilonewton) =>
        RoundUp(kilonewton / Seilwindevorgaben.TragfaehigkeitKilonewtonJeTonne);

    /// <summary>
    /// The smallest Rundschlinge that carries <paramref name="tonnen"/> put on as <paramref name="art"/>,
    /// or <see langword="null"/> when not even the largest does.
    /// </summary>
    public static Rundschlinge? KleinsteRundschlinge(decimal tonnen, Anschlagart art)
    {
        ArgumentNullException.ThrowIfNull(art);
        return Seilwindevorgaben.Rundschlingen.FirstOrDefault(r => r.Tonnen * art.Lastfaktor >= tonnen);
    }

    /// <summary>The smallest Rundschlinge for each <see cref="Seilwindevorgaben.Anschlagarten"/>.</summary>
    public static IReadOnlyList<Rundschlingenwahl> Rundschlingen(decimal tonnen) =>
        Seilwindevorgaben.Anschlagarten.Select(a => new Rundschlingenwahl(a, KleinsteRundschlinge(tonnen, a))).ToList();

    /// <summary>
    /// Works a whole case through. The fewest strands whose <see cref="Leistung"/> reaches the
    /// Zugkraft decide the <see cref="Umlenkung"/>; past one lose Rolle, that is a hint, not a setup.
    /// </summary>
    public static Seilwindeergebnis Rechne(
        decimal tonnen, Untergrundklasse untergrund, Lastart last, decimal grad, decimal nennzugkraft)
    {
        ArgumentNullException.ThrowIfNull(untergrund);
        var gewichtskraft = Gewichtskraft(tonnen);
        var faktor = untergrund.Faktor(last);
        var widerstand = Widerstand(gewichtskraft, faktor);
        var neigung = Neigung(gewichtskraft, grad);
        var zugkraft = widerstand + neigung;
        var leistungen = Enumerable.Range(1, Seilwindevorgaben.MaxStraenge)
            .Select(n => Leistung(nennzugkraft, n))
            .ToArray();
        var straenge = Array.FindIndex(leistungen, l => l >= zugkraft) + 1;
        var umlenkung = straenge switch
        {
            1 => Umlenkung.Direkt,
            2 => Umlenkung.LoseRolle,
            3 => Umlenkung.ZweiRollen,
            _ => Umlenkung.ReichtNicht,
        };

        return new(
            gewichtskraft,
            faktor,
            widerstand,
            neigung,
            zugkraft,
            nennzugkraft,
            leistungen,
            umlenkung,
            straenge == 0 ? null : Seilkraft(zugkraft, straenge),
            Aufrichten(gewichtskraft));
    }

    private static decimal RoundUp(decimal value) => Math.Ceiling(Math.Round(value * 10m, NoiseDecimals)) / 10m;

    private static decimal RoundDown(decimal value) => Math.Floor(Math.Round(value * 10m, NoiseDecimals)) / 10m;
}

/// <summary>
/// Which setup the helper names. A Feuerwehr normally carries one Rolle, so <see cref="ZweiRollen"/>
/// is shown in red with a hint, and <see cref="ReichtNicht"/> in red without one.
/// </summary>
public enum Umlenkung
{
    Direkt,
    LoseRolle,
    ZweiRollen,
    ReichtNicht,
}

/// <summary>
/// One case worked through, in kN. <see cref="Leistungen"/> holds what the device delivers over 1, 2
/// and 3 strands. <see cref="Seilkraft"/> is <see langword="null"/> when no setup reaches the Zugkraft.
/// </summary>
public sealed record Seilwindeergebnis(
    decimal Gewichtskraft,
    decimal Faktor,
    decimal Widerstand,
    decimal Neigung,
    decimal Zugkraft,
    decimal Nennzugkraft,
    IReadOnlyList<decimal> Leistungen,
    Umlenkung Umlenkung,
    decimal? Seilkraft,
    decimal Aufrichten)
{
    /// <summary>The strands of the setup named: 1 to 3, or 0 when nothing reaches.</summary>
    public int Straenge => Umlenkung switch
    {
        Umlenkung.Direkt => 1,
        Umlenkung.LoseRolle => 2,
        Umlenkung.ZweiRollen => 3,
        _ => 0,
    };

    /// <summary>
    /// What is missing in the red states: against one lose Rolle while 2 Rollen would do, against 2
    /// Rollen when nothing does. Zero otherwise.
    /// </summary>
    public decimal Fehlt => Umlenkung switch
    {
        Umlenkung.ZweiRollen => Zugkraft - Leistungen[1],
        Umlenkung.ReichtNicht => Zugkraft - Leistungen[2],
        _ => 0m,
    };

    /// <summary>
    /// What the Anschlagmittel at the Festpunkt carries: the Seilende behind one lose Rolle (1 × S),
    /// the feste Rolle of 2 Rollen (2 × S). <see langword="null"/> for a direct pull or no setup.
    /// </summary>
    public decimal? Festpunkt => Umlenkung switch
    {
        Umlenkung.LoseRolle => Seilkraft,
        Umlenkung.ZweiRollen => 2m * Seilkraft,
        _ => null,
    };
}

/// <summary>
/// One Anschlagart and the smallest Rundschlinge for it, <see langword="null"/> when none is enough.
/// </summary>
public sealed record Rundschlingenwahl(Anschlagart Art, Rundschlinge? Schlinge)
{
    /// <summary>What the Rundschlinge carries put on this way, in t.</summary>
    public decimal? Traegt => Schlinge is { } s ? s.Tonnen * Art.Lastfaktor : null;
}
