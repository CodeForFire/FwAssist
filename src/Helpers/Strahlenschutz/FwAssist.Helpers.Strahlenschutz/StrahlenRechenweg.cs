using FwAssist.Core;

namespace FwAssist.Helpers.Strahlenschutz;

/// <summary>
/// How the TKZ-Rechner gets to its dose rates, one German line per step, for the screen (#103).
/// Each line shows the rule, and once the values it needs are entered, the user's own numbers
/// worked through. Every figure comes from <see cref="Strahlenschutzvorgaben"/>, and every result
/// from <see cref="StrahlenRechner"/>, so the text cannot drift from the arithmetic.
/// </summary>
public static class StrahlenRechenweg
{
    /// <summary>The smallest dose rate shown as a number, in µSv/h. Below it the result reads "unter 0,01 µSv/h".</summary>
    public const decimal Kleinstwert = 0.01m;

    /// <summary>The rule of thumb behind the step to another distance.</summary>
    public const string Abstandsgesetz =
        "Abstandsquadratgesetz: doppelter Abstand, ein Viertel der Dosisleistung. Gilt für eine punktförmige Quelle.";

    /// <summary>Which way every result is rounded.</summary>
    public const string SichereSeite = "Zur sicheren Seite gerechnet: aufgerundet auf zwei Stellen.";

    private const decimal MikroJeMilli = 1000m;

    private static readonly string Bezug = Meter(Strahlenschutzvorgaben.TkzBezugsabstandMeter);

    private static readonly string JeTkz = $"{Wie(Strahlenschutzvorgaben.MikrosievertProStundeJeTkz)} µSv/h";

    private static readonly string EineTkz =
        $"1 TKZ steht für {Wie(Strahlenschutzvorgaben.MikrosievertProStundeJeTkz / MikroJeMilli)} mSv/h in {Bezug}.";

    /// <summary>
    /// The steps of TKZ. A value that is <see langword="null"/> has not been entered, or is not
    /// valid, and its steps show the rule alone.
    /// </summary>
    public static IReadOnlyList<string> Tkz(decimal? tkz, decimal? abstandMeter)
    {
        var bezugMeter = Strahlenschutzvorgaben.TkzBezugsabstandMeter;
        string amBezug;
        string imAbstand;
        if (tkz is { } t)
        {
            var gezaehlt = StrahlenRechner.TkzGezaehlt(t);
            var dosis = StrahlenRechner.TkzAmBezugsabstand(t);
            var nullband = gezaehlt == t ? string.Empty : $" TKZ {Wie(t)} zählt als {Wie(gezaehlt)}.";
            amBezug = $"In {Bezug}: {Wie(gezaehlt)} × {JeTkz} = {Dosis(dosis)}"
                + $"{Aufgerundet(gezaehlt * Strahlenschutzvorgaben.MikrosievertProStundeJeTkz, dosis)}.{nullband}";
            imAbstand = abstandMeter is { } a && a != bezugMeter
                ? $"In {Meter(a)}: {Dosis(dosis)} × {Faktor(a)} = {Dosis(StrahlenRechner.Tkz(t, a))}"
                    + $"{Aufgerundet(dosis * (bezugMeter / a) * (bezugMeter / a), StrahlenRechner.Tkz(t, a))}."
                : AndererAbstand(abstandMeter);
        }
        else
        {
            amBezug = $"In {Bezug}: TKZ × {JeTkz}. {EineTkz}";
            imAbstand = AndererAbstand(abstandMeter);
        }

        return [amBezug, imAbstand, Abstandsgesetz, SichereSeite];
    }

    /// <summary>A dose rate as read: mSv/h from 1.000 µSv/h on, two significant figures either way.</summary>
    public static string Dosis(decimal mikroProStunde)
    {
        if (mikroProStunde < Kleinstwert)
        {
            return $"unter {Formatting.Number(Kleinstwert, 2)} µSv/h";
        }

        return mikroProStunde >= MikroJeMilli
            ? $"{Zahl(mikroProStunde / MikroJeMilli)} mSv/h"
            : $"{Zahl(mikroProStunde)} µSv/h";
    }

    /// <summary>A distance as typed: "2,5 m" stays 2,5, never rounded to what the user did not type.</summary>
    public static string Meter(decimal value) => $"{Wie(value)} m";

    /// <summary>The rule for another distance, with the distance once it is entered.</summary>
    private static string AndererAbstand(decimal? abstandMeter) =>
        abstandMeter is { } a && a != Strahlenschutzvorgaben.TkzBezugsabstandMeter
            ? $"In {Meter(a)}: Dosisleistung in {Bezug} × {Faktor(a)}."
            : $"In einem anderen Abstand: Dosisleistung in {Bezug} × ({Bezug} ÷ Abstand)².";

    private static string Faktor(decimal abstandMeter) => $"({Bezug} ÷ {Meter(abstandMeter)})²";

    /// <summary>
    /// The note that a step was rounded. Rounding to two significant figures changes a value by 1 %
    /// at least; the noise a repeating decimal leaves is far below that and is not rounding.
    /// </summary>
    private static string Aufgerundet(decimal exakt, decimal gerundet) =>
        Math.Round(exakt / gerundet, StrahlenRechner.NoiseDecimals) == 1m ? string.Empty : ", aufgerundet";

    // Two significant figures need one decimal below 10, two below 1, and so on.
    private static string Zahl(decimal value)
    {
        var decimals = 0;
        for (var limit = 10m; value < limit && decimals < 3; limit /= 10m)
        {
            decimals++;
        }

        return Formatting.Number(value, decimals);
    }

    /// <summary>A number with as many decimals as it was written with: "2", "0,05", "2,5".</summary>
    private static string Wie(decimal value) => Formatting.Number(value, value.Scale);
}
