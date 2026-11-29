namespace FwAssist.Helpers.Schaummittel;

/// <summary>
/// The foam arithmetic, both ways. Schaummittel is the Zumischrate's share of the Gemisch, the rest
/// of the Gemisch is Wasser, and the Verschäumungszahl says how many litres of foam one litre of
/// Gemisch makes.
/// <para>
/// Rounding always errs towards having too much: what is needed rounds up, what can be made rounds
/// down. No allowance for lost foam is built in; the caller passes one as a Zuschlag.
/// </para>
/// </summary>
public static class SchaumRechner
{
    /// <summary>Litres in a cubic metre: foam is counted in m³, Gemisch in litres.</summary>
    public const decimal LiterJeKubikmeter = 1000m;

    /// <summary>The whole of the Gemisch, in per cent: Wasser is what the Zumischrate leaves of it.</summary>
    public const decimal Ganzes = 100m;

    // Repeating decimals land just beside the true value, and a ceiling would turn 100.00000001 into
    // 101. Six places are far finer than anything shown and far coarser than that noise.
    internal const int NoiseDecimals = 6;

    /// <summary>
    /// What the supplies make. Without a <paramref name="wasserLiter"/> water is unlimited. Each step
    /// starts from the rounded result of the one before, so every figure can be worked through by
    /// hand from the figures on screen (#103).
    /// </summary>
    public static VorratErgebnis Vorrat(
        decimal schaummittelLiter,
        decimal? wasserLiter,
        decimal zumischProzent,
        decimal verschaeumungszahl)
    {
        var gemisch = GemischAusVorrat(schaummittelLiter, zumischProzent);
        var limit = Limit.Schaummittel;
        if (wasserLiter is { } wasser && GemischAusVorrat(wasser, Ganzes - zumischProzent) < gemisch)
        {
            gemisch = GemischAusVorrat(wasser, Ganzes - zumischProzent);
            limit = Limit.Wasser;
        }

        return new VorratErgebnis(
            SchaumAusGemisch(gemisch, verschaeumungszahl),
            gemisch,
            Anteil(gemisch, zumischProzent),
            Anteil(gemisch, Ganzes - zumischProzent),
            limit);
    }

    /// <summary>
    /// What it takes to fill a room, with a Zuschlag on top for foam that is lost. Each step starts
    /// from the rounded result of the one before, as in <see cref="Vorrat"/>.
    /// </summary>
    public static RaumErgebnis Raum(
        decimal laengeMeter,
        decimal breiteMeter,
        decimal hoeheMeter,
        decimal zuschlagProzent,
        decimal zumischProzent,
        decimal verschaeumungszahl)
    {
        var volumen = Raumvolumen(laengeMeter, breiteMeter, hoeheMeter);
        var schaum = SchaumMitZuschlag(volumen, zuschlagProzent);
        var gemisch = GemischFuerSchaum(schaum, verschaeumungszahl);

        return new RaumErgebnis(
            volumen,
            schaum,
            gemisch,
            Anteil(gemisch, zumischProzent),
            Anteil(gemisch, Ganzes - zumischProzent));
    }

    /// <summary>How much Gemisch a supply that is <paramref name="prozent"/> of it lasts for, in whole litres, rounded down.</summary>
    public static decimal GemischAusVorrat(decimal liter, decimal prozent) => RoundDown(liter * Ganzes / prozent, 0);

    /// <summary>The foam a Gemisch makes, in m³, rounded down to a tenth.</summary>
    public static decimal SchaumAusGemisch(decimal gemischLiter, decimal verschaeumungszahl) =>
        RoundDown(gemischLiter * verschaeumungszahl / LiterJeKubikmeter, 1);

    /// <summary>How much of a Gemisch is <paramref name="prozent"/> of it, in whole litres, rounded up.</summary>
    public static decimal Anteil(decimal gemischLiter, decimal prozent) => RoundUp(gemischLiter * prozent / Ganzes, 0);

    /// <summary>A room's volume, in m³, rounded up to a tenth.</summary>
    public static decimal Raumvolumen(decimal laengeMeter, decimal breiteMeter, decimal hoeheMeter) =>
        RoundUp(laengeMeter * breiteMeter * hoeheMeter, 1);

    /// <summary>The foam a room needs with a Zuschlag for losses, in m³, rounded up to a tenth.</summary>
    public static decimal SchaumMitZuschlag(decimal volumenKubikmeter, decimal zuschlagProzent) =>
        RoundUp(volumenKubikmeter * (Ganzes + zuschlagProzent) / Ganzes, 1);

    /// <summary>The Gemisch that makes this much foam, in whole litres, rounded up.</summary>
    public static decimal GemischFuerSchaum(decimal schaumKubikmeter, decimal verschaeumungszahl) =>
        RoundUp(schaumKubikmeter * LiterJeKubikmeter / verschaeumungszahl, 0);

    private static decimal RoundUp(decimal value, int decimals)
    {
        var scale = Scale(decimals);
        return Math.Ceiling(Math.Round(value * scale, NoiseDecimals)) / scale;
    }

    private static decimal RoundDown(decimal value, int decimals)
    {
        var scale = Scale(decimals);
        return Math.Floor(Math.Round(value * scale, NoiseDecimals)) / scale;
    }

    private static decimal Scale(int decimals) => decimals == 0 ? 1m : 10m;
}

/// <summary>Which supply decides how much foam can be made.</summary>
public enum Limit
{
    Schaummittel,
    Wasser,
}

/// <summary>What the supplies make. Litres are whole, foam is in tenths of a cubic metre.</summary>
public sealed record VorratErgebnis(
    decimal SchaumKubikmeter,
    decimal GemischLiter,
    decimal SchaummittelLiter,
    decimal WasserLiter,
    Limit Limit);

/// <summary>What a room needs. Litres are whole, volumes are in tenths of a cubic metre.</summary>
public sealed record RaumErgebnis(
    decimal VolumenKubikmeter,
    decimal SchaumKubikmeter,
    decimal GemischLiter,
    decimal SchaummittelLiter,
    decimal WasserLiter);
