using FwAssist.Core;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// How the Wasserförderung gets to its Richtwerte, one German line per step, for SO WIRD GERECHNET
/// (#14). Before there is a route each line shows the rule; with one, the user's own numbers. Every
/// figure is one the plan holds, so the text cannot drift from the arithmetic.
/// </summary>
public static class WasserfoerderungRechenweg
{
    public const string Mindestens =
        "Es dauert länger, wenn der Druck langsam gesteigert wird. Verlegen und Aufbauen kommen dazu.";

    public static IReadOnlyList<string> Zeilen(Foerderauftrag auftrag, Pumpenplan? plan)
    {
        ArgumentNullException.ThrowIfNull(auftrag);
        var r = auftrag.Reibung;
        List<string> zeilen =
        [
            $"Verfügbar je Abschnitt: {Zahl(auftrag.Ausgangsdruck)} bar Ausgangsdruck − {Zahl(auftrag.Eingangsdruck)} bar Eingangsdruck = {Zahl(auftrag.Verfuegbar)} bar.",
            Reibung(auftrag),
        ];
        if (auftrag.Restdruck is { } rest)
        {
            zeilen.Insert(1, ZumBehaelter(auftrag, rest));
        }

        if (plan is null || plan.Pumpen == 0)
        {
            zeilen.AddRange(
            [
                $"Abstand in der Ebene: {Zahl(auftrag.Verfuegbar)} bar ÷ {Zahl(r.BarJe100Meter)} bar × 100 m, abgerundet {Anzeige.Meter(auftrag.AbstandInDerEbene)}.{BisZumBehaelter(auftrag)}",
                "Höhe: 10 m bergauf kosten 1 bar, 10 m bergab bringen 1 bar.",
                "Die nächste Pumpe steht, wo Reibung und Höhe den verfügbaren Druck aufgebraucht haben. Das wird für jeden Meter geprüft, auch für eine Kuppe dazwischen.",
                $"Füllen: Länge × {Formatting.Number(auftrag.Schlauch.LiterJeMeter, 2)} l/m × Zahl der Leitungen ÷ Förderstrom, aufgerundet auf volle Minuten.",
                Mindestens,
            ]);
        }
        else
        {
            zeilen.AddRange(plan.Abschnitte.Select(a => Abschnitt(plan, a)));
            zeilen.Add($"Schläuche: je Abschnitt Länge ÷ {auftrag.Schlauch.LaengeMeter} m{(auftrag.Schlauch.IsLaengeAngenommen ? " (angenommen)" : string.Empty)}, aufgerundet{Mal(auftrag.Leitungen, "Leitungen")}, zusammen {Formatting.Number(plan.Schlaeuche)}.");
            zeilen.Add($"Reserveschläuche: {plan.Pumpen} {(plan.Pumpen == 1 ? "Pumpe" : "Pumpen")} × {Foerdervorgaben.ReserveschlaeucheJePumpe}{Mal(auftrag.Leitungen, "Leitungen")} = {Formatting.Number(plan.Reserveschlaeuche)}.");
            zeilen.Add($"Reservepumpen: {plan.Pumpen} ÷ {Foerdervorgaben.PumpenJeReservepumpe}, aufgerundet {plan.Reservepumpen}.");
            zeilen.Add($"Wasser in der Strecke: {Anzeige.Meter(plan.Laenge)} × {Formatting.Number(auftrag.Schlauch.LiterJeMeter, 2)} l/m{Mal(auftrag.Leitungen, "Leitungen")} = {Formatting.Number(plan.Fuellmenge)} l.");
            zeilen.Add($"Füllen: {Formatting.Number(plan.Fuellmenge)} l ÷ {Formatting.Number(auftrag.Foerderstrom)} l/min, aufgerundet {Formatting.Number(plan.Fuellminuten)} min. {Mindestens}");
        }

        zeilen.Add(auftrag.IsBehaelter ? Foerdervorgaben.SchaltreiheOffen : Foerdervorgaben.Schaltreihe);
        return zeilen;
    }

    private static string Reibung(Foerderauftrag auftrag)
    {
        var r = auftrag.Reibung;
        var text = auftrag.Leitungen == 1
            ? "Reibung: "
            : $"Je Leitung {Formatting.Number(auftrag.Foerderstrom)} l/min ÷ {auftrag.Leitungen} = {Gerundet(auftrag.JeLeitung)} l/min. Reibung: ";
        var gerechnet = r.LiterJeMinute == auftrag.JeLeitung ? string.Empty : ", der nächsthöhere Tabellenwert";
        return $"{text}{Zahl(r.BarJe100Meter)} bar je 100 m bei {Formatting.Number(r.LiterJeMinute)} l/min im {auftrag.Schlauch.Art}-Schlauch{gerechnet} ({auftrag.Schlauch.ReibungQuelle}).";
    }

    private static string ZumBehaelter(Foerderauftrag auftrag, decimal rest)
    {
        var text = $"Letzter Abschnitt zum Behälter: {Zahl(auftrag.Ausgangsdruck)} bar Ausgangsdruck − {Zahl(rest)} bar Restdruck = {Zahl(auftrag.Ausgangsdruck - rest)} bar.";
        if (rest > 0m)
        {
            text += $" Der Restdruck hebt das Wasser {Zahl(rest * Foerdervorgaben.MeterJeBar)} m hoch, über den Rand des Behälters.";
        }

        return $"{text} Unterwegs müssen {Zahl(auftrag.Eingangsdruck)} bar bleiben, außer der Druck ist nirgends niedriger als am Behälter.";
    }

    private static string BisZumBehaelter(Foerderauftrag auftrag) => auftrag.Restdruck is { } rest
        ? $" Bis zum Behälter: {Zahl(auftrag.Ausgangsdruck - rest)} bar ÷ {Zahl(auftrag.Reibung.BarJe100Meter)} bar × 100 m, abgerundet {Anzeige.Meter(auftrag.LetzterAbstandInDerEbene)}."
        : string.Empty;

    private static string Abschnitt(Pumpenplan plan, Abschnitt a)
    {
        var auftrag = plan.Auftrag;
        var hoehe = a.Hoehe / Foerdervorgaben.MeterJeBar;
        var imBehaelter = plan.EndetImBehaelter(a);
        var abgabe = imBehaelter ? "Behälter" : "Abgabe";
        var ziel = a.Nummer == plan.Pumpen ? abgabe : $"{a.Nummer + 1}";
        var text = $"Pumpe {a.Nummer} bis {ziel}: Reibung {Anzeige.Meter(a.Laenge)} × {Zahl(auftrag.Reibung.BarJe100Meter)} ÷ 100 = {Zahl(a.Reibung)} bar, "
            + $"Höhe {Anzeige.Hoehe(a.Hoehe)} ÷ 10 = {Zahl(hoehe)} bar. "
            + $"{Zahl(auftrag.Ausgangsdruck)} − {Zahl(a.Reibung)} {(hoehe < 0 ? "+" : "−")} {Zahl(Math.Abs(hoehe))} = {Zahl(a.Enddruck)} bar";
        var gezeigt = imBehaelter ? Anzeige.BarZahlGenau(a.Enddruck) : Anzeige.BarZahl(a.Enddruck);
        text += a.Enddruck == Math.Round(a.Enddruck, imBehaelter ? 2 : 1) ? "." : $", abgerundet {gezeigt}.";

        // A hilltop decides, not the end: without this line the reader wonders why the pump stands so early.
        if (a.NiedrigsterBei < a.Bis && a.NiedrigsterDruck < a.Enddruck)
        {
            text += $" Unterwegs am wenigsten bei {Anzeige.Meter(a.NiedrigsterBei)}: {Anzeige.Bar(a.NiedrigsterDruck)}.";
        }

        // Only where it decides something: Foerderhinweise warns of it.
        var gefaelle = a.Ruhedruck - auftrag.Ausgangsdruck;
        return a.Ruhedruck > auftrag.Schlauch.Arbeitsdruck
            ? $"{text} Bei stehendem Wasser ohne Reibung: {Zahl(auftrag.Ausgangsdruck)} + {Zahl(gefaelle * Foerdervorgaben.MeterJeBar)}\u00A0m Gefälle ÷ 10 = {Zahl(a.Ruhedruck)} bar, Arbeitsdruck {Zahl(auftrag.Schlauch.Arbeitsdruck)} bar."
            : text;
    }

    private static string Mal(int leitungen, string was) => leitungen == 1 ? string.Empty : $" × {leitungen} {was}";

    private static string Gerundet(decimal zahl) => zahl == Math.Round(zahl) ? Zahl(zahl) : $"rund {Formatting.Number(zahl, 0)}";

    private static string Zahl(decimal zahl) => Anzeige.Zahl(zahl);
}
