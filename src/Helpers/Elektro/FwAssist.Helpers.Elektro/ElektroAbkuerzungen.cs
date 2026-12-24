using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Elektro;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class ElektroAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("AC", "Wechselspannung (alternating current)", nameof(ElektroSeite.Abstand), nameof(ElektroSeite.PvSpeicher)),
        new("ADR", "Übereinkommen über die Beförderung gefährlicher Güter auf der Straße", nameof(ElektroSeite.PvSpeicher)),
        new("AGBF", "Arbeitsgemeinschaft der Leiter der Berufsfeuerwehren", nameof(ElektroSeite.PvSpeicher), nameof(ElektroSeite.EFahrzeug)),
        new("BM", "Mehrzweckstrahlrohr mit B-Kupplung", nameof(ElektroSeite.Loeschen)),
        new("CM", "Mehrzweckstrahlrohr mit C-Kupplung", nameof(ElektroSeite.Loeschen)),
        new("DC", "Gleichspannung (direct current)", nameof(ElektroSeite.Abstand), nameof(ElektroSeite.PvSpeicher)),
        new("DFV", "Deutscher Feuerwehrverband", nameof(ElektroSeite.PvSpeicher), nameof(ElektroSeite.EFahrzeug)),
        new("DGUV", "Deutsche Gesetzliche Unfallversicherung", nameof(ElektroSeite.Regeln), nameof(ElektroSeite.Freileitung), nameof(ElektroSeite.PvSpeicher), nameof(ElektroSeite.Einsatz)),
        new("HS", "Hochspannung: über AC 1.000\u00A0V oder DC 1.500\u00A0V", nameof(ElektroSeite.Regeln), nameof(ElektroSeite.Loeschen)),
        new("HV", "Hochvolt: das Antriebsnetz im E-Fahrzeug", nameof(ElektroSeite.EFahrzeug)),
        new("IEC", "International Electrotechnical Commission: internationale Normen der Elektrotechnik", nameof(ElektroSeite.EFahrzeug)),
        new("kV", "Kilovolt: 1\u00A0kV = 1.000\u00A0V", nameof(ElektroSeite.Abstand), nameof(ElektroSeite.Loeschen), nameof(ElektroSeite.Freileitung)),
        new("MS", "Mittelspannung: hier bis 30\u00A0kV", nameof(ElektroSeite.Freileitung)),
        new("NS", "Niederspannung: bis AC 1.000\u00A0V oder DC 1.500\u00A0V", nameof(ElektroSeite.Regeln), nameof(ElektroSeite.Abstand), nameof(ElektroSeite.Loeschen), nameof(ElektroSeite.Freileitung)),
        new("PV", "Photovoltaik: Strom aus Sonnenlicht"),
        new("SPE-PRCD", "Tragbarer Fehlerstrom-Schutzschalter mit geschaltetem Schutzleiter", nameof(ElektroSeite.Einsatz)),
        new("VDE", "Verband der Elektrotechnik Elektronik Informationstechnik"),
    ];
}
