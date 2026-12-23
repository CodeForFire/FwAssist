using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Funkalphabet;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class FunkalphabetAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("BOS", "Behörden und Organisationen mit Sicherheitsaufgaben"),
        new("DIN", "Deutsches Institut für Normung"),
        new("NATO", "North Atlantic Treaty Organization: Nordatlantikpakt"),
    ];
}
