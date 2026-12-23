using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Tuis;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class TuisAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("SAR", "Search and Rescue: Such- und Rettungsdienst", nameof(TuisSeite.Stufen)),
        new("TUIS", "Transport-Unfall-Informations- und Hilfeleistungssystem der chemischen Industrie"),
        new("UN", "UN-Nummer: vierstellige Stoffnummer der Vereinten Nationen", nameof(TuisSeite.Bereithalten)),
    ];
}
