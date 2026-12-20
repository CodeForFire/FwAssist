using FwAssist.AppLogic.Services.Map;
using FwAssist.Core;

namespace FwAssist.Helpers.Hydranten;

/// <summary>One hydrant in the list of the nearest, with how far it is from the Einsatzstelle.</summary>
/// <param name="Point">The hydrant.</param>
/// <param name="Metres">The Luftlinie from the Einsatzstelle, in whole metres.</param>
/// <param name="Nummer">Its place in the list, 1 for the nearest; its flag on the map carries it too (#213).</param>
public sealed record HydrantRow(WaterPoint Point, int Metres, int Nummer)
{
    /// <summary>
    /// How many B-Schläuche the Luftlinie takes, by <see cref="Schlauchbedarf.BSchlaeuche"/>. The
    /// hose follows the street, so this is the least it takes, never the exact count.
    /// </summary>
    public int BSchlaeuche => Schlauchbedarf.BSchlaeuche(Metres);

    /// <summary>
    /// "Überflurhydrant · DN 150": the Bauart, or what else OSM says it is, and the Nennweite when
    /// OSM has one, written as the map marker writes it (<see cref="WaterPointMarking"/>).
    /// </summary>
    public string Title => Point.NominalDiameter is { } dn
        ? $"{Point.Title} · DN {Formatting.UngroupedNumber(dn)}"
        : Point.Title;

    /// <summary>"120 m Luftlinie · mind. 6 B-Schläuche".</summary>
    public string Text =>
        $"{Formatting.Number(Metres)} m Luftlinie · mind. {Formatting.Number(BSchlaeuche)} {(BSchlaeuche == 1 ? "B-Schlauch" : "B-Schläuche")}";
}
