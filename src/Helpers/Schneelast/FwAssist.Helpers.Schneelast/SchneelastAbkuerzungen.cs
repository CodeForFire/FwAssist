using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Schneelast;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class SchneelastAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("DFV", "Deutscher Feuerwehrverband", nameof(SchneelastSeite.Einsatz)),
        new("DIBt", "Deutsches Institut für Bautechnik", nameof(SchneelastSeite.Zone)),
        new("DIN EN", "Europäische Norm in der deutschen Fassung", nameof(SchneelastSeite.Zone)),
        new("kN/m²", "Kilonewton je Quadratmeter: 1\u00A0kN/m² sind etwa 100\u00A0kg auf jedem Quadratmeter", nameof(SchneelastSeite.Wiegen), nameof(SchneelastSeite.Zone)),
        new("NA", "Nationaler Anhang: was eine europäische Norm in Deutschland festlegt", nameof(SchneelastSeite.Zone)),
        new("THW", "Technisches Hilfswerk", nameof(SchneelastSeite.Wiegen), nameof(SchneelastSeite.Einsatz)),
    ];
}
