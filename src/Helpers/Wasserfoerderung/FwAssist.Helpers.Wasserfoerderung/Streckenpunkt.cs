using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>A point of a Schlauchstrecke.</summary>
/// <param name="Position">Where it is.</param>
/// <param name="Hoehe">Its height in metres, absolute or only against the others of its route; null where unknown.</param>
/// <param name="NachLuecke">Nothing is known of the way from the point before: it is the Luftlinie.</param>
public sealed record Streckenpunkt(GeoPoint Position, double? Hoehe, bool NachLuecke = false);
