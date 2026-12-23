using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Zmz;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class ZmzAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("ABC", "Atomar, biologisch, chemisch", nameof(ZmzSeite.Lagen)),
        new("AGBF", "Arbeitsgemeinschaft der Leiter der Berufsfeuerwehren", nameof(ZmzSeite.Lagen), nameof(ZmzSeite.Regeln)),
        new("BOS", "Behörden und Organisationen mit Sicherheitsaufgaben", nameof(ZmzSeite.Regeln)),
        new("CBRN", "Chemisch, biologisch, radiologisch, nuklear", nameof(ZmzSeite.Regeln)),
        new("CFK", "Kohlenstofffaserverstärkter Kunststoff", nameof(ZmzSeite.Lagen)),
        new("DFV", "Deutscher Feuerwehrverband", nameof(ZmzSeite.Lagen), nameof(ZmzSeite.Regeln)),
        new("FwDV", "Feuerwehr-Dienstvorschrift", nameof(ZmzSeite.Regeln)),
        new("GAMS", "Gefahr erkennen, Absperren, Menschenrettung, Spezialkräfte", nameof(ZmzSeite.Lagen), nameof(ZmzSeite.Flugunfall), nameof(ZmzSeite.Regeln)),
        new("GFK", "Glasfaserverstärkter Kunststoff", nameof(ZmzSeite.Lagen)),
        new("GSI", "Gefechtsschadeninstandsetzung: Trupp, der beschädigte Militärfahrzeuge fahrbereit macht", nameof(ZmzSeite.Lagen), nameof(ZmzSeite.Begriffe)),
        new("INSARAG", "International Search and Rescue Advisory Group: Netzwerk der Vereinten Nationen für Such- und Rettungsteams", nameof(ZmzSeite.Signale)),
        new("OvWa", "Offizier vom Wachdienst", nameof(ZmzSeite.Begriffe)),
        new("PSA", "Persönliche Schutzausrüstung", nameof(ZmzSeite.Lagen)),
        new("SAR", "Search and Rescue: Such- und Rettungsdienst", nameof(ZmzSeite.Lagen)),
        new("UN", "UN-Nummer: vierstellige Stoffnummer der Vereinten Nationen", nameof(ZmzSeite.Flugunfall)),
        new("VG", "Verteidigungsgeräte-Norm", nameof(ZmzSeite.Begriffe)),
        new("ZMZ", "Zivil-Militärische Zusammenarbeit"),
    ];
}
