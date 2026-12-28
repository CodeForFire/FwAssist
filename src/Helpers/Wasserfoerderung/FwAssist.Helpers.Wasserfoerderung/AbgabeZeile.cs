namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>The Wasserabgabe, the end of the list PUMPEN UND ABSCHNITTE (#325). It has no number, because it is no calculated pump.</summary>
/// <param name="Marke">Its mark on the map, for the same sign in the list.</param>
/// <param name="Titel">"Wasserabgabe bei 1.350 m".</param>
/// <param name="Angaben">"An Pumpe · geschlossene Schaltreihe": what stands there, and the Schaltreihe.</param>
/// <param name="NichtErreicht">Why the plan does not get there; null when it does.</param>
public sealed record AbgabeZeile(Kartenmarke Marke, string Titel, string Angaben, string? NichtErreicht)
{
    internal static AbgabeZeile Von(Pumpenplan plan, Strecke strecke) => new(
        Kartenmarke.Wasserabgabe(strecke.Linie[^1], plan.Auftrag),
        $"Wasserabgabe bei {Anzeige.Meter(plan.Laenge)}",
        plan.Auftrag.IsBehaelter ? "In offenen Behälter · offene Schaltreihe" : "An Pumpe · geschlossene Schaltreihe",
        plan.ZuSteilAb is { } ab ? $"Nicht erreicht: Ab {Anzeige.Meter(ab)} ist die Strecke zu steil." : null);
}
