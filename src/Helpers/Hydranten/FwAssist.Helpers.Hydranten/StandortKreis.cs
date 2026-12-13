using FwAssist.Core.Map;

namespace FwAssist.Helpers.Hydranten;

/// <summary>
/// The circle around the MEIN STANDORT dot: where the phone may be, as far as its location service
/// can tell.
/// </summary>
/// <param name="Position">The middle, the dot itself.</param>
/// <param name="Durchmesser">Across, in map pixels at the zoom on screen.</param>
public sealed record StandortKreis(GeoPoint Position, double Durchmesser);
