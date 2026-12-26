namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>A pump and the hose behind it, as PUMPEN UND ABSCHNITTE lists them.</summary>
/// <param name="Nummer">The pump's number on the map.</param>
/// <param name="IsEntnahme">It stands at the Wasserentnahme, which has its own shape.</param>
/// <param name="Titel">"Verstärkerpumpe bei 350 m".</param>
/// <param name="Angaben">"250 m · +34 m · 13 B-Schläuche".</param>
/// <param name="DruckLabel">"Eingangsdruck an Pumpe 3:".</param>
/// <param name="Druck">"1,6 bar".</param>
public sealed record AbschnittZeile(string Nummer, bool IsEntnahme, string Titel, string Angaben, string DruckLabel, string Druck)
{
    /// <summary>The whole card for a screen reader.</summary>
    public string Name => $"Pumpe {Nummer}. {Titel}. {Angaben}. {DruckLabel} {Druck}.";

    internal static AbschnittZeile Von(Abschnitt a, Pumpenplan plan) => new(
        Core.Formatting.Number(a.Nummer),
        a.Nummer == 1,
        $"{(a.Nummer == 1 ? "Wasserentnahme" : "Verstärkerpumpe")} bei {Anzeige.Meter(a.Von)}",
        $"{Anzeige.Meter(a.Laenge)} · {Anzeige.Hoehe(a.Hoehe)} · {Anzeige.Schlaeuche(a.Schlaeuche, plan.Auftrag)}",
        a.Nummer == plan.Pumpen ? "Druck an der Wasserabgabe:" : $"Eingangsdruck an Pumpe {a.Nummer + 1}:",
        Anzeige.Bar(a.Enddruck));
}
