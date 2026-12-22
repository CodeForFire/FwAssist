using FwAssist.Core;

namespace FwAssist.Helpers.Hydranten;

/// <summary>
/// How the Hydrantenkarte gets to the B-Schläuche of a hydrant, one German line per step (#60).
/// The rule stands under the list; the card works the open hydrant's own numbers through, starting
/// from the rounded metres the screen shows, so every line can be recomputed by hand.
/// </summary>
public static class HydrantenRechenweg
{
    private static readonly string Laenge = Formatting.Number(Schlauchbedarf.BSchlauchLaenge);

    /// <summary>The rule, before a hydrant is chosen.</summary>
    public static IReadOnlyList<string> Regel { get; } =
    [
        "Schlauchweg: über Straßen und Wege vom Fahrzeug, das das Wasser bekommt, bis zum Hydranten, "
            + "so wie die Leitung verlegt wird. Vom nächsten Weg zum Hydranten gerade.",
        $"B-Schläuche: Schlauchweg ÷ {Laenge} m je B-Schlauch, aufgerundet. Jede angefangene Länge zählt.",
        "Ohne Straßennetz zählt die Luftlinie, die gerade Linie über Grund. Die Leitung ist länger, darum steht „mind.“ davor.",
    ];

    /// <summary>The steps for <paramref name="row"/>; the rule when there is none.</summary>
    public static IReadOnlyList<string> Zeilen(HydrantRow? row)
    {
        if (row is null)
        {
            return Regel;
        }

        var luftlinie = Formatting.Number(row.Metres);
        if (row.WegMetres is { } weg)
        {
            var rest = row.Weg is { } route ? (int)Math.Round(route.RestMetres) : 0;
            return
            [
                rest > 0
                    ? $"Schlauchweg: {Formatting.Number(weg)} m über Straßen und Wege, davon {Formatting.Number(rest)} m vom Weg zum Hydranten."
                    : $"Schlauchweg: {Formatting.Number(weg)} m über Straßen und Wege.",
                Schlaeuche(weg, row.BSchlaeuche),
                $"Luftlinie zum Vergleich: {luftlinie} m.",
            ];
        }

        return
        [
            $"Luftlinie: {luftlinie} m, die gerade Linie über Grund. Ein Schlauchweg ist nicht berechnet.",
            Schlaeuche(row.Metres, row.BSchlaeuche) + " Die Leitung ist länger, darum mindestens.",
        ];
    }

    private static string Schlaeuche(int metres, int schlaeuche) =>
        $"B-Schläuche: {Formatting.Number(metres)} m ÷ {Laenge} m = {Formatting.Number((decimal)metres / Schlauchbedarf.BSchlauchLaenge, 1)}, "
        + $"aufgerundet {Formatting.Number(schlaeuche)}.";
}
