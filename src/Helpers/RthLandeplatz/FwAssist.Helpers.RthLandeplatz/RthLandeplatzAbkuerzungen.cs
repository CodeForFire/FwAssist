using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.RthLandeplatz;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class RthLandeplatzAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("AAO", "Alarm- und Ausrückeordnung"),
        new("ABC-Pulver", "Löschpulver für die Brandklassen A, B und C"),
        new("FluSi", "Flugsicherheit: Alarmstichwort für den Landeplatz"),
        new("MANV", "Massenanfall von Verletzten"),
        new("RTH", "Rettungshubschrauber"),
        new("RTW", "Rettungswagen"),
        new("SAR", "Search and Rescue: Such- und Rettungsdienst"),
        new("TMO", "Trunked Mode Operation: Netzbetrieb im Digitalfunk"),
    ];
}
