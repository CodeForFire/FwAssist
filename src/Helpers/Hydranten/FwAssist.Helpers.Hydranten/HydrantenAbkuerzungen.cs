using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Hydranten;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class HydrantenAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("DN", "Nennweite: ungefährer Innendurchmesser in mm"),
        new("FZG", "Fahrzeug"),
    ];
}
