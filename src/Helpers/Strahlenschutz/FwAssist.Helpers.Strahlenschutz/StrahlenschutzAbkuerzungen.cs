using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Strahlenschutz;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class StrahlenschutzAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("ADR", "Übereinkommen über die Beförderung gefährlicher Güter auf der Straße", nameof(Modus.Tkz)),
        new("AtG", "Atomgesetz", nameof(Modus.Einsatz)),
        new("BfS", "Bundesamt für Strahlenschutz", nameof(Modus.Strahlung)),
        new("Bq", "Becquerel: Zerfälle pro Sekunde", nameof(Modus.Strahlung)),
        new("EN", "Europäische Norm", nameof(Modus.Einsatz)),
        new("FwDV", "Feuerwehr-Dienstvorschrift"),
        new("Gy", "Gray: vom Gewebe aufgenommene Strahlungsenergie (Energiedosis)", nameof(Modus.Strahlung)),
        new("mSv", "Millisievert: 1.000\u00A0mSv = 1\u00A0Sv"),
        new("StrlSchG", "Strahlenschutzgesetz", nameof(Modus.Einsatz)),
        new("Sv", "Sievert: Dosis, bewertet nach ihrer Wirkung auf den Menschen", nameof(Modus.Strahlung)),
        new("TKZ", "Transportkennzahl: steht auf den Gefahrzetteln 7B und 7C"),
        new("µSv", "Mikrosievert: 1.000\u00A0µSv = 1\u00A0mSv"),
    ];
}
