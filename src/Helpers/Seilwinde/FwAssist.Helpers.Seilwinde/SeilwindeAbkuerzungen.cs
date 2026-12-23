using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Seilwinde;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class SeilwindeAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("HLF", "Hilfeleistungslöschgruppenfahrzeug", nameof(SeilwindeSeite.Umlenkungen)),
        new("kN", "Kilonewton, Einheit der Kraft: 10\u00A0kN sind etwa das Gewicht von 1\u00A0t"),
        new("MZ", "Mehrzweckzug: Seilzug mit Handbetrieb", nameof(SeilwindeSeite.Zugkraft)),
        new("PWT", "Pomp Windentechnologie, Hersteller", nameof(SeilwindeSeite.Zugkraft)),
        new("S", "Seilkraft: die Kraft in einem Strang", nameof(SeilwindeSeite.Umlenkungen)),
    ];
}
