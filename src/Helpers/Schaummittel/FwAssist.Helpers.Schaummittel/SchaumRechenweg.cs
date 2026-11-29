using FwAssist.Core;

namespace FwAssist.Helpers.Schaummittel;

/// <summary>
/// How the Schaummittel-Rechner gets to its results, one German line per step, for the screen (#103).
/// Each line shows the rule. A value the user has entered takes the place of its name, and once a
/// step has all it needs, the line ends in that step's result. Every result comes from
/// <see cref="SchaumRechner"/>, so the text cannot drift from the arithmetic.
/// </summary>
public static class SchaumRechenweg
{
    /// <summary>Which way every result is rounded.</summary>
    public const string SichereSeite =
        "Zur sicheren Seite gerechnet: Was die Vorräte ergeben, wird abgerundet, was gebraucht wird, aufgerundet.";

    private const string GanzeLiterAb = ", abgerundet auf ganze Liter";

    private const string GanzeLiterAuf = ", aufgerundet auf ganze Liter";

    private const string ZehntelAb = ", abgerundet auf 0,1 m³";

    private const string ZehntelAuf = ", aufgerundet auf 0,1 m³";

    private static readonly string JeKubikmeter = $"{Formatting.Number(SchaumRechner.LiterJeKubikmeter, 0)} l/m³";

    private static readonly string Ganzes = Prozent(SchaumRechner.Ganzes);

    /// <summary>
    /// The steps of VORRAT. A value that is <see langword="null"/> has not been entered, or is not
    /// valid, and its name stands in its place.
    /// </summary>
    public static IReadOnlyList<string> Vorrat(
        decimal? schaummittelLiter,
        decimal? wasserLiter,
        decimal? zumischProzent,
        decimal? verschaeumungszahl)
    {
        decimal? ausSchaummittel = schaummittelLiter is { } s && zumischProzent is { } z1
            ? SchaumRechner.GemischAusVorrat(s, z1)
            : null;
        decimal? ausWasser = wasserLiter is { } w && zumischProzent is { } z2
            ? SchaumRechner.GemischAusVorrat(w, SchaumRechner.Ganzes - z2)
            : null;
        decimal? gemisch = ausWasser is { } aw && ausSchaummittel is { } asm ? Math.Min(aw, asm) : ausSchaummittel;

        return
        [
            "Gemisch aus dem Schaummittel: "
                + Teilung(schaummittelLiter, "Schaummittel", Rate(zumischProzent), ausSchaummittel, zumischProzent),
            "Gemisch aus dem Wasser: "
                + Teilung(wasserLiter, "Wasser", Rest(zumischProzent), ausWasser, SchaumRechner.Ganzes - zumischProzent)
                + (wasserLiter is null ? " Ohne Wasservorrat unbegrenzt." : " Der kleinere Wert zählt."),
            Schaum(gemisch, verschaeumungszahl),
            Schaummittel(gemisch, zumischProzent),
            Wasser(gemisch, zumischProzent),
            SichereSeite,
        ];
    }

    /// <summary>
    /// The steps of RAUM. A value that is <see langword="null"/> has not been entered, or is not
    /// valid, and its name stands in its place. An empty Zuschlag is 0 % by the time it arrives here.
    /// </summary>
    public static IReadOnlyList<string> Raum(
        decimal? laengeMeter,
        decimal? breiteMeter,
        decimal? hoeheMeter,
        decimal? zuschlagProzent,
        decimal? zumischProzent,
        decimal? verschaeumungszahl)
    {
        decimal? volumen = laengeMeter is { } l && breiteMeter is { } b && hoeheMeter is { } h
            ? SchaumRechner.Raumvolumen(l, b, h)
            : null;
        decimal? schaum = volumen is { } v1 && zuschlagProzent is { } z1
            ? SchaumRechner.SchaumMitZuschlag(v1, z1)
            : null;
        decimal? gemisch = schaum is { } s1 && verschaeumungszahl is { } vz1
            ? SchaumRechner.GemischFuerSchaum(s1, vz1)
            : null;

        var raum = $"Raum: {Term(laengeMeter, "Länge", Meter)} × {Term(breiteMeter, "Breite", Meter)} "
            + $"× {Term(hoeheMeter, "Höhe", Meter)}";
        var zuschlag = $"({Ganzes} + {Term(zuschlagProzent, "Zuschlag", z => $"{Prozent(z)} Zuschlag")})";
        var schaumZeile = $"Schaum: {Term(volumen, "Raum", Kubikmeter)} × {zuschlag}";
        var gemischZeile = $"Gemisch: {Term(schaum, "Schaum", Kubikmeter)} × {JeKubikmeter} "
            + $"÷ {Term(verschaeumungszahl, "Verschäumungszahl", Wie)}";

        return
        [
            volumen is { } v && laengeMeter is { } l2 && breiteMeter is { } b2 && hoeheMeter is { } h2
                ? $"{raum} = {Kubikmeter(v)}{Gerundet(l2 * b2 * h2, v, ", aufgerundet")}."
                : $"{raum}{ZehntelAuf}.",
            schaum is { } s && volumen is { } v2 && zuschlagProzent is { } z
                ? $"{schaumZeile} = {Kubikmeter(s)}"
                    + $"{Gerundet(v2 * (SchaumRechner.Ganzes + z) / SchaumRechner.Ganzes, s, ", aufgerundet")}."
                : $"{schaumZeile}{ZehntelAuf}.",
            gemisch is { } g && schaum is { } s2 && verschaeumungszahl is { } vz
                ? $"{gemischZeile} = {Liter(g)}"
                    + $"{Gerundet(s2 * SchaumRechner.LiterJeKubikmeter / vz, g, ", aufgerundet")}."
                : $"{gemischZeile}{GanzeLiterAuf}.",
            Schaummittel(gemisch, zumischProzent),
            Wasser(gemisch, zumischProzent),
            SichereSeite,
        ];
    }

    /// <summary>A supply divided by its share of the Gemisch: "200 l ÷ 3 % = 6.666 l, abgerundet."</summary>
    private static string Teilung(decimal? liter, string name, string anteil, decimal? gemisch, decimal? prozent) =>
        gemisch is { } g && liter is { } l && prozent is { } p
            ? $"{Wie(l)} l ÷ {anteil} = {Liter(g)}{Gerundet(l * SchaumRechner.Ganzes / p, g, ", abgerundet")}."
            : $"{Term(liter, name, x => $"{Wie(x)} l")} ÷ {anteil}{GanzeLiterAb}.";

    private static string Schaum(decimal? gemisch, decimal? verschaeumungszahl)
    {
        var zeile = $"Schaum: {Term(gemisch, "Gemisch", Liter)} × {Term(verschaeumungszahl, "Verschäumungszahl", Wie)} "
            + $"÷ {JeKubikmeter}";
        if (gemisch is not { } g || verschaeumungszahl is not { } vz)
        {
            return $"{zeile}{ZehntelAb}.";
        }

        var schaum = SchaumRechner.SchaumAusGemisch(g, vz);
        return $"{zeile} = {Kubikmeter(schaum)}"
            + $"{Gerundet(g * vz / SchaumRechner.LiterJeKubikmeter, schaum, ", abgerundet")}.";
    }

    private static string Schaummittel(decimal? gemisch, decimal? zumischProzent) =>
        "Schaummittel: " + Anteil(gemisch, Rate(zumischProzent), zumischProzent);

    private static string Wasser(decimal? gemisch, decimal? zumischProzent) =>
        "Wasser: " + Anteil(gemisch, Rest(zumischProzent), SchaumRechner.Ganzes - zumischProzent);

    /// <summary>A share of the Gemisch: "6.666 l × 97 % = 6.467 l, aufgerundet."</summary>
    private static string Anteil(decimal? gemisch, string anteil, decimal? prozent)
    {
        var zeile = $"{Term(gemisch, "Gemisch", Liter)} × {anteil}";
        if (gemisch is not { } g || prozent is not { } p)
        {
            return $"{zeile}{GanzeLiterAuf}.";
        }

        var liter = SchaumRechner.Anteil(g, p);
        return $"{zeile} = {Liter(liter)}{Gerundet(g * p / SchaumRechner.Ganzes, liter, ", aufgerundet")}.";
    }

    private static string Rate(decimal? zumischProzent) => Term(zumischProzent, "Zumischrate", Prozent);

    /// <summary>What the Zumischrate leaves of the Gemisch for the water: "97 %".</summary>
    private static string Rest(decimal? zumischProzent) =>
        zumischProzent is { } z ? Prozent(SchaumRechner.Ganzes - z) : $"({Ganzes} − Zumischrate)";

    /// <summary>The value where it is known, its name where not.</summary>
    private static string Term(decimal? value, string name, Func<decimal, string> format) =>
        value is { } v ? format(v) : name;

    /// <summary>
    /// The note that a step was rounded. The noise a repeating decimal leaves is not rounding: it is
    /// dropped the way <see cref="SchaumRechner"/> drops it.
    /// </summary>
    private static string Gerundet(decimal exakt, decimal gerundet, string hinweis) =>
        Math.Round(exakt, SchaumRechner.NoiseDecimals) == gerundet ? string.Empty : hinweis;

    private static string Liter(decimal value) => $"{Formatting.Number(value, 0)} l";

    private static string Kubikmeter(decimal value) => $"{Formatting.Number(value, 1)} m³";

    private static string Meter(decimal value) => $"{Wie(value)} m";

    private static string Prozent(decimal value) => $"{Wie(value)} %";

    /// <summary>A number with as many decimals as it was written with: "3", "0,5", "2,5".</summary>
    private static string Wie(decimal value) => Formatting.Number(value, value.Scale);
}
