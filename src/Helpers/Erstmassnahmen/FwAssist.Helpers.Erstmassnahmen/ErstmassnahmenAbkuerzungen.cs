using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Erstmassnahmen;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class ErstmassnahmenAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("ABC", "Atomar, biologisch, chemisch", nameof(ErstmassnahmenSeite.Gams), nameof(ErstmassnahmenSeite.Erkunden)),
        new("AGBF", "Arbeitsgemeinschaft der Leiter der Berufsfeuerwehren", nameof(ErstmassnahmenSeite.Erkunden)),
        new("DFV", "Deutscher Feuerwehrverband", nameof(ErstmassnahmenSeite.Erkunden)),
        new("ELW", "Einsatzleitwagen", nameof(ErstmassnahmenSeite.Erkunden)),
        new("ERI", "Emergency Response Intervention Cards: Einsatzkarten für Gefahrgutunfälle", nameof(ErstmassnahmenSeite.Erkunden)),
        new("FwDV", "Feuerwehr-Dienstvorschrift"),
        new("GAMS", "Gefahr erkennen, Absperren, Menschenrettung, Spezialkräfte"),
        new("TUIS", "Transport-Unfall-Informations- und Hilfeleistungssystem der chemischen Industrie", nameof(ErstmassnahmenSeite.Erkunden)),
        new("UEG", "Untere Explosionsgrenze", nameof(ErstmassnahmenSeite.Absperren)),
        new("UN", "UN-Nummer: vierstellige Stoffnummer der Vereinten Nationen", nameof(ErstmassnahmenSeite.Erkunden)),
    ];
}
