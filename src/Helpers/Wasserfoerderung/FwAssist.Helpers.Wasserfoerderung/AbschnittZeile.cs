namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>A pump and the hose behind it, as PUMPEN UND ABSCHNITTE lists them.</summary>
/// <param name="Nummer">The pump's number on the map.</param>
/// <param name="IsEntnahme">It stands at the Wasserentnahme, which has its own shape.</param>
/// <param name="Titel">"Verstärkerpumpe bei 350 m".</param>
/// <param name="Angaben">"250 m · +34 m · 13 B-Schläuche", in one line for the alarm.</param>
/// <param name="Schlauchweg">"250 m": the hose to the next entry of the list.</param>
/// <param name="Schlaeuche">"13 B-Schläuche": what it takes to lay it.</param>
/// <param name="Hoehe">"Höhe +34 m", over the same hose.</param>
/// <param name="DruckLabel">"Eingangsdruck an Pumpe 3:".</param>
/// <param name="Druck">"1,6 bar".</param>
public sealed record AbschnittZeile(string Nummer, bool IsEntnahme, string Titel, string Angaben, string Schlauchweg, string Schlaeuche, string Hoehe, string DruckLabel, string Druck)
{
    /// <summary>The whole card for a screen reader.</summary>
    public string Name => $"Pumpe {Nummer}. {Titel}. {Angaben}. {DruckLabel} {Druck}.";

    internal static AbschnittZeile Von(Abschnitt a, Pumpenplan plan) => new(
        Core.Formatting.Number(a.Nummer),
        a.Nummer == 1,
        $"{(a.Nummer == 1 ? "Wasserentnahme" : "Verstärkerpumpe")} bei {Anzeige.Meter(a.Von)}",
        $"{Anzeige.Meter(a.Laenge)} · {Anzeige.Hoehe(a.Hoehe)} · {Anzeige.Schlaeuche(a.Schlaeuche, plan.Auftrag)}",
        Anzeige.Meter(a.Laenge),
        Anzeige.SchlaeucheJeLeitung(a.Schlaeuche, plan.Auftrag),
        $"Höhe {Anzeige.Hoehe(a.Hoehe)}",
        DruckLabelVon(a, plan),
        plan.EndetImBehaelter(a) ? Anzeige.BarGenau(a.Enddruck) : Anzeige.Bar(a.Enddruck));

    private static string DruckLabelVon(Abschnitt a, Pumpenplan plan)
    {
        if (a.Nummer != plan.Pumpen)
        {
            return $"Eingangsdruck an Pumpe {a.Nummer + 1}:";
        }

        return plan.EndetImBehaelter(a) ? "Druck am Behälter:" : "Druck an der Wasserabgabe:";
    }
}
