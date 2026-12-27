using FwAssist.Core.Map;

namespace FwAssist.AppLogic.Services.Map.Elevation;

/// <summary>
/// The heights of every shown Kartenpaket as one surface. Packs overlap only in their buffer,
/// where both hold the same DGM5 cells, so the first pack that has a height answers.
/// </summary>
public sealed class ElevationSet(IReadOnlyList<GeoTiffElevation> grids)
{
    public IReadOnlyList<GeoTiffElevation> Grids { get; } = grids ?? throw new ArgumentNullException(nameof(grids));

    /// <summary>The heights of <paramref name="packs"/>; a pack without its heights adds none.</summary>
    public static ElevationSet Of(IEnumerable<InstalledRegionPack> packs)
    {
        ArgumentNullException.ThrowIfNull(packs);
        return new ElevationSet([.. packs.Where(p => !p.LacksHeights).Select(p => new GeoTiffElevation(p.ElevationPath))]);
    }

    /// <summary>The height in metres above NHN at <paramref name="point"/>, or null where no pack has one.</summary>
    public double? HeightAt(GeoPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        var (easting, northing) = Utm32.FromGeo(point);
        return HeightAt(easting, northing);
    }

    /// <summary>The height at an EPSG:25832 position, or null where no pack has one.</summary>
    public double? HeightAt(double easting, double northing)
    {
        foreach (var grid in Grids)
        {
            if (grid.HeightAt(easting, northing) is { } height)
            {
                return height;
            }
        }

        return null;
    }
}
