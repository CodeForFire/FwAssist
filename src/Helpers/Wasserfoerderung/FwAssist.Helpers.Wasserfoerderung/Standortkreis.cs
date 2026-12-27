using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>The phone on the map, with the circle it may be in.</summary>
/// <param name="Position">Where the phone is.</param>
/// <param name="Durchmesser">The circle across, in map pixels; 0 when it would hide under the dot.</param>
public sealed record Standortkreis(GeoPoint Position, double Durchmesser);
