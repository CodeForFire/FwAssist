using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Stoppuhr;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class StoppuhrAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("HLF", "Hilfeleistungslöschgruppenfahrzeug"),
        new("LF", "Löschgruppenfahrzeug"),
        new("LP", "Leistungsprüfung"),
        new("RW", "Rüstwagen"),
        new("THL", "Technische Hilfeleistung"),
    ];
}
