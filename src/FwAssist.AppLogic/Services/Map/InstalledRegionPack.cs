namespace FwAssist.AppLogic.Services.Map;

/// <summary>A Kartenpaket unpacked on this device.</summary>
/// <param name="Info">What the catalogue said about the pack when it was installed.</param>
/// <param name="FolderPath">The folder holding the pack's files, each under its FORMAT.md name.</param>
/// <param name="HasRoads">
/// The road graph of this very edition lies beside the pack, so routes can be computed on the device.
/// </param>
/// <param name="LacksHeights">
/// The pack was installed by a version of the app that did not keep its heights, so it has to be
/// downloaded again to have them (#14).
/// </param>
public sealed record InstalledRegionPack(RegionPackInfo Info, string FolderPath, bool HasRoads = false, bool LacksHeights = false)
{
    /// <summary>The map, as vector tiles.</summary>
    public const string VectorTilesFileName = "map.pmtiles";

    public const string WaterFileName = "water.geojson";

    /// <summary>The pack's area, as its zip carries it.</summary>
    public const string BoundaryFileName = "boundary.geojson";

    /// <summary>The heights, a GeoTIFF of the DGM5; see <see cref="LacksHeights"/>.</summary>
    public const string ElevationFileName = "elevation.tif";

    /// <summary>The road graph, a GeoPackage; see <see cref="HasRoads"/>.</summary>
    public const string RoadsFileName = "roads.gpkg";

    /// <summary>The road graph's own description, which names the pack edition it was built with.</summary>
    public const string RoadsManifestFileName = "roads.json";

    public string VectorTilesPath => Path.Join(FolderPath, VectorTilesFileName);

    public string WaterPath => Path.Join(FolderPath, WaterFileName);

    public string BoundaryPath => Path.Join(FolderPath, BoundaryFileName);

    public string ElevationPath => Path.Join(FolderPath, ElevationFileName);

    public string RoadsPath => Path.Join(FolderPath, RoadsFileName);
}
