using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class WasserfoerderungAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("DIN", "Deutsches Institut für Normung"),
        new("EN", "Europäische Norm"),
        new("FP", "Feuerlöschkreiselpumpe nach DIN 14420"),
        new("FPN", "Feuerlöschkreiselpumpe mit Normaldruck nach EN 1028-1"),
        new("GPX", "GPS Exchange Format, Dateiformat für Strecken und Punkte auf der Karte"),
    ];
}
