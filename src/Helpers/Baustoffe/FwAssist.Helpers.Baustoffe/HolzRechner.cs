namespace FwAssist.Helpers.Baustoffe;

/// <summary>
/// The Abbrand of a timber member by the reduced cross-section method of DIN EN 1995-1-2 (#16):
/// the charred depth is βn × t, and a heated layer of d0 = 7 mm under it no longer carries
/// (4.2.2), scaled by k0 = t / 20 below 20 minutes.
/// <para>
/// Rounding errs towards less wood: depths round up to whole millimetres, what is left rounds down.
/// Each step starts from the rounded result of the one before, so every figure on screen can be
/// worked through by hand (#103).
/// </para>
/// </summary>
public static class HolzRechner
{
    /// <summary>d0, the heated layer that no longer carries, in millimetres (4.2.2).</summary>
    public const decimal DurchwaermteSchichtMm = 7m;

    /// <summary>From this many minutes on, the heated layer counts in full (k0 = 1).</summary>
    public const decimal VolleSchichtAbMinuten = 20m;

    /// <summary>Millimetres in a centimetre: depths are counted in mm, the member in cm.</summary>
    public const decimal MmJeCm = 10m;

    /// <summary>The whole, in per cent.</summary>
    public const decimal Ganzes = 100m;

    // Repeating decimals land just beside the true value, and a ceiling would turn 24.00000001 into
    // 25. Six places are far finer than anything shown and far coarser than that noise.
    private const int NoiseDecimals = 6;

    private const decimal Ganz = 1m;

    private const decimal Zehntel = 0.1m;

    /// <summary>
    /// βn in mm/min, from DIN EN 1995-1-2, Tabelle 3.1. It is the rate for fire from several sides,
    /// with the corners rounded, and it is used for one side too: it is the higher one, so the
    /// Restquerschnitt stays a rectangle and errs towards less wood.
    /// </summary>
    public static decimal Abbrandrate(Holzart holz) => holz switch
    {
        Holzart.Vollholz => 0.8m,
        Holzart.Brettschichtholz => 0.7m,
        Holzart.Laubholz => 0.55m,
        _ => throw new ArgumentOutOfRangeException(nameof(holz), holz, "Unbekannte Holzart."),
    };

    /// <summary>How many times the depth comes off the width.</summary>
    public static int SeitenInDerBreite(Brandseiten seiten) => seiten == Brandseiten.EineSeite ? 0 : 2;

    /// <summary>How many times the depth comes off the height.</summary>
    public static int SeitenInDerHoehe(Brandseiten seiten) => seiten == Brandseiten.AlleSeiten ? 2 : 1;

    /// <summary>
    /// Whether a Rest-Biegewiderstand is shown. A column gets none: its buckling resistance drops
    /// faster than its area and depends on its length, which the screen does not ask for.
    /// </summary>
    public static bool HatBiegewiderstand(Brandseiten seiten) => seiten != Brandseiten.AlleSeiten;

    /// <summary>The charred depth, βn × t, rounded up to whole millimetres.</summary>
    public static decimal AbbrandMm(decimal rate, decimal minuten) => AufGanz(rate * minuten);

    /// <summary>k0 × d0: the full 7 mm from 20 minutes on, t / 20 of it before.</summary>
    public static decimal DurchwaermtMm(decimal minuten) =>
        DurchwaermteSchichtMm * Math.Min(minuten, VolleSchichtAbMinuten) / VolleSchichtAbMinuten;

    /// <summary>Charred and heated together, rounded up to whole millimetres.</summary>
    public static decimal WirksamMm(decimal abbrandMm, decimal durchwaermtMm) => AufGanz(abbrandMm + durchwaermtMm);

    /// <summary>What is left of one side, rounded down to 0,1 cm and never below nothing.</summary>
    public static decimal RestCm(decimal cm, int seiten, decimal wirksamMm) =>
        Math.Max(0m, Ab(cm - (seiten * wirksamMm / MmJeCm), Zehntel));

    /// <summary>The share of <paramref name="teil"/> in <paramref name="ganzes"/>, in whole per cent, rounded down.</summary>
    public static decimal Prozent(decimal teil, decimal ganzes) => Ab(teil / ganzes * Ganzes, Ganz);

    /// <summary>What is left after <paramref name="minuten"/> in the fire.</summary>
    public static HolzErgebnis Rechne(Holzart holz, Brandseiten seiten, decimal breiteCm, decimal hoeheCm, decimal minuten)
    {
        var rate = Abbrandrate(holz);
        var abbrand = AbbrandMm(rate, minuten);
        var durchwaermt = DurchwaermtMm(minuten);
        var wirksam = WirksamMm(abbrand, durchwaermt);
        var restBreite = RestCm(breiteCm, SeitenInDerBreite(seiten), wirksam);
        var restHoehe = RestCm(hoeheCm, SeitenInDerHoehe(seiten), wirksam);
        if (restBreite <= 0m || restHoehe <= 0m)
        {
            restBreite = 0m;
            restHoehe = 0m;
        }

        var ausgang = AufGanz(breiteCm * hoeheCm);
        var rest = Ab(restBreite * restHoehe, Ganz);
        HolzBiegung? biegung = null;
        if (HatBiegewiderstand(seiten))
        {
            var biegungAusgang = AufGanz(breiteCm * hoeheCm * hoeheCm);
            var biegungRest = Ab(restBreite * restHoehe * restHoehe, Ganz);
            biegung = new HolzBiegung(biegungAusgang, biegungRest, Prozent(biegungRest, biegungAusgang));
        }

        return new HolzErgebnis(rate, abbrand, durchwaermt, wirksam, restBreite, restHoehe, ausgang, rest, Prozent(rest, ausgang), biegung);
    }

    private static decimal AufGanz(decimal value) => Math.Ceiling(Math.Round(value, NoiseDecimals));

    private static decimal Ab(decimal value, decimal schritt) =>
        Math.Floor(Math.Round(value / schritt, NoiseDecimals)) * schritt;
}
