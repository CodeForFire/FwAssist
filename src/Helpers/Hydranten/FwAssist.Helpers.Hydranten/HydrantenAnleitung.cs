namespace FwAssist.Helpers.Hydranten;

/// <summary>
/// What to do next on the map, in German, for the room beside it on a wide screen while neither a
/// list nor a hydrant's card is open (#337). The symbols are explained in the view, which draws them.
/// </summary>
public static class HydrantenAnleitung
{
    /// <summary>While the vehicle is being placed; the banner on the map says how.</summary>
    public static IReadOnlyList<string> Setzen { get; } =
    [
        "Ist das Fahrzeug gesetzt, zeigt NÄCHSTE HYDRANTEN die nächsten mit Schlauchweg und B-Schläuchen.",
    ];

    /// <summary>Once the vehicle is set.</summary>
    public static IReadOnlyList<string> Suchen { get; } =
    [
        "NÄCHSTE HYDRANTEN zeigt die nächsten mit Schlauchweg und B-Schläuchen.",
        "Oder tippe auf einen Hydranten auf der Karte.",
        "Keine Hydranten zu sehen: Karte mit + vergrößern.",
    ];
}
