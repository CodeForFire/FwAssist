using FwAssist.Core;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>The helper's figures as the user reads them. Pressures round down, so none is promised that is not there.</summary>
public static class Anzeige
{
    /// <summary>"1.350 m".</summary>
    public static string Meter(int meter) => $"{Formatting.Number(meter)}\u00A0m";

    /// <summary>"+23 m", "−4,5 m", "±0 m".</summary>
    public static string Hoehe(decimal meter) => meter == 0m ? "±0\u00A0m" : $"{(meter > 0 ? "+" : "−")}{Zahl(Math.Abs(meter))}\u00A0m";

    /// <summary>"1,5 bar", rounded down to 0.1.</summary>
    public static string Bar(decimal bar) => $"{BarZahl(bar)}\u00A0bar";

    /// <summary>The number of <see cref="Bar"/> alone.</summary>
    public static string BarZahl(decimal bar) => Vorzeichen(Math.Floor(bar * 10m) / 10m, 1);

    /// <summary>"0,15 bar", rounded down to 0.01, for the little that has to arrive at a Behälter.</summary>
    public static string BarGenau(decimal bar) => $"{BarZahlGenau(bar)}\u00A0bar";

    /// <summary>The number of <see cref="BarGenau"/> alone.</summary>
    public static string BarZahlGenau(decimal bar) => Vorzeichen(Math.Floor(bar * 100m) / 100m, 2);

    /// <summary>A number with the decimals it has and no more, "1,2", "350", "−2,35".</summary>
    public static string Zahl(decimal zahl)
    {
        var stellen = 0;
        while (stellen < 4 && zahl != Math.Round(zahl, stellen))
        {
            stellen++;
        }

        return Vorzeichen(zahl, stellen);
    }

    /// <summary>"69 B-Schläuche".</summary>
    public static string Schlaeuche(int anzahl, Foerderauftrag auftrag)
    {
        ArgumentNullException.ThrowIfNull(auftrag);
        return $"{Formatting.Number(anzahl)}\u00A0{auftrag.Schlauch.Art}-{(anzahl == 1 ? "Schlauch" : "Schläuche")}";
    }

    /// <summary>"25 B-Längen" for one line, "2 × 25 B-Längen" for two.</summary>
    public static string Laengen(int schlaeuche, Foerderauftrag auftrag)
    {
        ArgumentNullException.ThrowIfNull(auftrag);
        var jeLeitung = schlaeuche / auftrag.Leitungen;
        var leitungen = auftrag.Leitungen == 1 ? string.Empty : $"{auftrag.Leitungen}\u00A0×\u00A0";
        return $"{leitungen}{Formatting.Number(jeLeitung)}\u00A0{auftrag.Schlauch.Art}-{(jeLeitung == 1 ? "Länge" : "Längen")}";
    }

    /// <summary>"1 Verstärkerpumpe", "4 Verstärkerpumpen".</summary>
    public static string Verstaerkerpumpen(int anzahl) =>
        anzahl == 0 ? "Keine Verstärkerpumpe" : $"{Formatting.Number(anzahl)}\u00A0Verstärkerpumpe{(anzahl == 1 ? string.Empty : "n")}";

    // A true minus sign, as on every other page.
    private static string Vorzeichen(decimal zahl, int stellen) =>
        (zahl < 0m ? "−" : string.Empty) + Formatting.Number(Math.Abs(zahl), stellen);
}
