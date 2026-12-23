using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.DekonPlatz;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class DekonPlatzAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("A-Stoffe", "Atomare, also radioaktive Stoffe", nameof(DekonStufe.Eins)),
        new("B-Stoffe", "Biologische Stoffe, zum Beispiel Krankheitserreger", nameof(DekonStufe.Eins)),
        new("Dekon", "Dekontamination"),
        new("GW Dekon P", "Gerätewagen Dekontamination Personal", nameof(DekonStufe.Drei)),
    ];
}
