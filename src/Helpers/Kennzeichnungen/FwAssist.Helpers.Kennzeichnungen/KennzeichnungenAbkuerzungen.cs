using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Kennzeichnungen;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class KennzeichnungenAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("AbfVerbrG", "Abfallverbringungsgesetz", nameof(KennzeichenGruppe.Warntafel)),
        new("ADR", "Übereinkommen über die Beförderung gefährlicher Güter auf der Straße", nameof(KennzeichenGruppe.Warntafel), nameof(KennzeichenGruppe.Gefahrzettel)),
        new("CLP", "Classification, Labelling and Packaging: EU-Verordnung zur Einstufung und Kennzeichnung von Stoffen", nameof(KennzeichenGruppe.Ghs)),
        new("GHS", "Globally Harmonized System: weltweit einheitliche Gefahrenkennzeichnung"),
        new("IGV", "Industriegaseverband", nameof(KennzeichenGruppe.Gasflasche)),
        new("KrWG", "Kreislaufwirtschaftsgesetz", nameof(KennzeichenGruppe.Warntafel)),
        new("LQ", "Limited Quantities: begrenzte Mengen", nameof(KennzeichenGruppe.Warntafel)),
        new("TRGS", "Technische Regeln für Gefahrstoffe", nameof(KennzeichenGruppe.Rohrleitung)),
        new("UN", "UN-Nummer: vierstellige Stoffnummer der Vereinten Nationen"),
        new("VO", "Verordnung", nameof(KennzeichenGruppe.Warntafel)),
    ];
}
