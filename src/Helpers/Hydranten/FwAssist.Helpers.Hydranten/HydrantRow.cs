using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core;

namespace FwAssist.Helpers.Hydranten;

/// <summary>One hydrant in the list of the nearest, with how far it is from the Einsatzstelle.</summary>
/// <param name="Point">The hydrant.</param>
/// <param name="Metres">The Luftlinie from the Einsatzstelle, in whole metres.</param>
/// <param name="Nummer">Its place in the list, 1 for the nearest, its flag on the map carries it too (#213); 0 on the card.</param>
/// <param name="WegMetres">
/// The Schlauchweg over streets and paths, in whole metres, the last straight stretch from the way to
/// the hydrant included; null when there is no road graph or no way was found.
/// </param>
/// <param name="Weg">The route the Schlauchweg follows; null with <paramref name="WegMetres"/>.</param>
public sealed record HydrantRow(WaterPoint Point, int Metres, int Nummer = 0, int? WegMetres = null, Route? Weg = null)
{
    /// <summary>The Schlauchweg was measured along the ways, not as the Luftlinie.</summary>
    public bool HasWeg => WegMetres is not null;

    /// <summary>
    /// How many B-Schläuche it takes, by <see cref="Schlauchbedarf.BSchlaeuche"/>: along the
    /// Schlauchweg when there is one, otherwise along the Luftlinie, which is the least it takes.
    /// </summary>
    public int BSchlaeuche => Schlauchbedarf.BSchlaeuche(WegMetres ?? Metres);

    /// <summary>
    /// "Überflurhydrant · DN 150": the Bauart, or what else OSM says it is, and the Nennweite when
    /// OSM has one, written as the map marker writes it (<see cref="WaterPointMarking"/>).
    /// </summary>
    public string Title => Point.NominalDiameter is { } dn
        ? $"{Point.Title} · DN {Formatting.UngroupedNumber(dn)}"
        : Point.Title;

    /// <summary>"180 m Schlauchweg · 9 B-Schläuche (Luftlinie 120 m)", or "120 m Luftlinie · mind. 6 B-Schläuche" without one.</summary>
    public string Text => WegMetres is { } weg
        ? $"{Formatting.Number(weg)} m Schlauchweg · {Schlaeuche} (Luftlinie {Formatting.Number(Metres)} m)"
        : $"{Formatting.Number(Metres)} m Luftlinie · mind. {Schlaeuche}";

    private string Schlaeuche => $"{Formatting.Number(BSchlaeuche)} {(BSchlaeuche == 1 ? "B-Schlauch" : "B-Schläuche")}";
}
