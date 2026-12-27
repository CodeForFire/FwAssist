using System.Text.Json;
using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Elevation;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.AppLogic.Services.Map.Tiles;
using FwAssist.Core.Map;
using FwAssist.Testing;

namespace FwAssist.Acceptance.Tests;

/// <summary>
/// A made-up Kartenpaket around Fürstenfeldbruck, installed the way <see cref="RegionPackLibrary"/>
/// leaves one: vector tiles at zoom 12 with made-up streets, houses, a Feuerwache, a school, a
/// Kita and a Musterbach around the Marktplatz in "Musterstadt", and a few hydrants and
/// Saugstellen there. No OSM data, so nothing in a screenshot or a fixture is a real map or hydrant.
/// </summary>
internal static class FictionalRegionPack
{
    public const string Attribution = "© OpenStreetMap contributors (ODbL).";

    /// <summary>Where the made-up Musterstraße 1 lies: the middle of the Marktplatz.</summary>
    public static readonly GeoPoint Musterstrasse1 = new(48.1785, 11.2555);

    /// <summary>Installs the pack under <paramref name="root"/>, with its road graph when <paramref name="roads"/>.</summary>
    public static void Install(string root, bool roads = true)
    {
        var folder = Directory.CreateDirectory(Path.Join(root, "ffb")).FullName;
        var info = new RegionPackInfo("Landkreis Fürstenfeldbruck", "ffb", 1, "https://example.org/ffb-v1.zip", 52_731_904, new string('a', 64), 10.9527, 48.0607, 11.4532, 48.3237, 0, 15, "2026-10-27T20:15:49Z", Attribution);
        File.WriteAllText(Path.Join(folder, "installed.json"), JsonSerializer.Serialize(info));

        File.WriteAllText(Path.Join(folder, InstalledRegionPack.WaterFileName), WaterPoints);
        File.WriteAllBytes(Path.Join(folder, InstalledRegionPack.VectorTilesFileName), VectorMap());
        WriteHeights(Path.Join(folder, InstalledRegionPack.ElevationFileName));

        // The road graph of the same made-up streets, so the Hydrantenkarte measures the Schlauchweg.
        if (!roads)
        {
            return;
        }

        RoadFixtures.WriteGraph(Path.Join(folder, InstalledRegionPack.RoadsFileName), Roads());
        File.WriteAllText(Path.Join(folder, InstalledRegionPack.RoadsManifestFileName), """{"formatVersion": 2, "slug": "ffb", "version": 1}""");
    }

    // Made-up ground that rises evenly northward from the end of the Hauptstraße, 5 m on 100 m, so a
    // Schlauchstrecke through the town needs a Verstärkerpumpe every 500 m.
    private static void WriteHeights(string path)
    {
        var (east, north) = Utm32.FromGeo(Musterstrasse1);
        var (_, south) = Utm32.FromGeo(new GeoPoint(48.1735, 11.2555));
        GeoTiffFixtures.Write(path, new GeoTiffFixtures.Grid(east - 1500, north + 1500, 5, 600, 600), (_, n) => (float)(520 + (0.05 * (n - south))));
    }

    // The streets drawn in VectorTile, split where they meet: the Musterstraße, the Hauptstraße and
    // the Bahnhofstraße cross at the Marktplatz, the Kirchgasse is one way southward over the
    // Musterstraße, and the Mühlweg is a footway across it.
    private static RoadEdge[] Roads()
    {
        GeoPoint P(double lat, double lon) => new(lat, lon);
        var markt = Musterstrasse1;
        var kirchMuster = P(48.1785, 11.2510);
        var muehlMuster = P(48.1785, 11.2583);
        return
        [
            RoadFixtures.WayThrough(1, 1, 2, [P(48.1785, 11.2490), kirchMuster], name: "Musterstraße"),
            RoadFixtures.WayThrough(2, 2, 3, [kirchMuster, markt], name: "Musterstraße"),
            RoadFixtures.WayThrough(3, 3, 4, [markt, muehlMuster], name: "Musterstraße"),
            RoadFixtures.WayThrough(4, 4, 5, [muehlMuster, P(48.1785, 11.2620)], name: "Musterstraße"),
            RoadFixtures.WayThrough(5, 6, 3, [P(48.1835, 11.2555), markt], name: "Hauptstraße"),
            RoadFixtures.WayThrough(6, 3, 7, [markt, P(48.1735, 11.2555)], name: "Hauptstraße"),
            RoadFixtures.WayThrough(7, 8, 3, [P(48.1815, 11.2495), markt], name: "Bahnhofstraße"),
            RoadFixtures.WayThrough(8, 3, 9, [markt, P(48.1755, 11.2615)], name: "Bahnhofstraße"),
            RoadFixtures.WayThrough(9, 10, 2, [P(48.1806, 11.2510), kirchMuster], driveBackward: false, name: "Kirchgasse"),
            RoadFixtures.WayThrough(10, 2, 11, [kirchMuster, P(48.1766, 11.2510)], driveBackward: false, name: "Kirchgasse"),
            RoadFixtures.WayThrough(11, 12, 4, [P(48.1800, 11.2575), muehlMuster], driveForward: false, driveBackward: false, name: "Mühlweg"),
            RoadFixtures.WayThrough(12, 4, 13, [muehlMuster, P(48.1772, 11.2590)], driveForward: false, driveBackward: false, name: "Mühlweg"),
        ];
    }

    private const string WaterPoints = """
        {"type": "FeatureCollection", "features": [
          {"type": "Feature", "geometry": {"type": "Point", "coordinates": [11.2549, 48.1788]}, "properties": {"emergency": "fire_hydrant", "osm": "node/900000001", "fire_hydrant:type": "underground", "fire_hydrant:diameter": "100", "fire_hydrant:position": "lane"}},
          {"type": "Feature", "geometry": {"type": "Point", "coordinates": [11.2566, 48.1781]}, "properties": {"emergency": "fire_hydrant", "osm": "node/900000002", "fire_hydrant:type": "pillar", "fire_hydrant:diameter": "150", "fire_hydrant:position": "sidewalk", "couplings:diameters": "B;B;A"}},
          {"type": "Feature", "geometry": {"type": "Point", "coordinates": [11.2537, 48.1776]}, "properties": {"emergency": "fire_hydrant", "osm": "node/900000003", "fire_hydrant:type": "underground", "fire_hydrant:diameter": "80"}},
          {"type": "Feature", "geometry": {"type": "Point", "coordinates": [11.2581, 48.1774]}, "properties": {"emergency": "suction_point", "osm": "node/900000004", "name": "Musterbach"}},
          {"type": "Feature", "geometry": {"type": "Point", "coordinates": [11.2560, 48.1792]}, "properties": {"emergency": "water_tank", "osm": "node/900000005", "water_tank:volume": "100 m³", "access": "private"}}
        ]}
        """;

    private const int VectorZoom = 12;

    // Made-up streets around the Marktplatz in the Protomaps schema, every feature in every
    // zoom-12 tile of the pack, as the same lon/lat. Deeper zooms are cut from these tiles.
    private static byte[] VectorMap()
    {
        var tiles = new List<(int Z, int X, int Y, byte[] Tile)>();
        for (var x = 2174; x <= 2178; x++)
        {
            for (var y = 1419; y <= 1423; y++)
            {
                tiles.Add((VectorZoom, x, y, VectorTile(x, y)));
            }
        }

        return VectorTileFixtures.Archive(tiles, maxZoom: VectorZoom);
    }

    private static byte[] VectorTile(int tileX, int tileY)
    {
        (int X, int Y) At(double lat, double lon)
        {
            var (worldX, worldY) = WebMercator.ToWorldPixel(new GeoPoint(lat, lon), VectorZoom);
            return ((int)Math.Round(((worldX / 256) - tileX) * 4096), (int)Math.Round(((worldY / 256) - tileY) * 4096));
        }

        (int X, int Y)[] Box(double south, double west, double north, double east) =>
            [At(north, west), At(north, east), At(south, east), At(south, west)];

        var polygon = VectorGeometryType.Polygon;
        var line = VectorGeometryType.LineString;
        (VectorGeometryType, (string, string)[], (int X, int Y)[][]) Road(string detail, string name, params (double Lat, double Lon)[] points) =>
            (line, [("kind_detail", detail), ("name", name)], [[.. points.Select(p => At(p.Lat, p.Lon))]]);

        var buildings = new List<(VectorGeometryType, (string, string)[], (int X, int Y)[][])>();
        for (var i = 0; i < 6; i++)
        {
            var west = 11.2522 + (i * 0.0012);
            buildings.Add((polygon, [("kind", "building"), ("addr_housenumber", ((2 * i) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture))], [Box(48.1788, west, 48.1794, west + 0.0008)]));
            buildings.Add((polygon, [("kind", "building"), ("addr_housenumber", ((2 * i) + 2).ToString(System.Globalization.CultureInfo.InvariantCulture))], [Box(48.1776, west, 48.1782, west + 0.0008)]));
        }

        return
        [
            .. VectorTileFixtures.Tile("earth", (polygon, [("kind", "earth")], [[(0, 0), (4096, 0), (4096, 4096), (0, 4096)]])),
            .. VectorTileFixtures.Tile(
                "landuse",
                (polygon, [("kind", "residential")], [Box(48.1762, 11.2505, 48.1810, 11.2605)]),
                (polygon, [("kind", "park")], [Box(48.1796, 11.2585, 48.1806, 11.2600)])),
            .. VectorTileFixtures.Tile(
                "water",
                (line, [("kind", "river"), ("name", "Musterbach")], [[At(48.1771, 11.2490), At(48.1768, 11.2550), At(48.1772, 11.2620)]])),
            .. VectorTileFixtures.Tile("buildings", [.. buildings]),
            .. VectorTileFixtures.Tile(
                "roads",
                Road("residential", "Musterstraße", (48.1785, 11.2490), (48.1785, 11.2620)),
                Road("primary", "Hauptstraße", (48.1835, 11.2555), (48.1735, 11.2555)),
                Road("secondary", "Bahnhofstraße", (48.1815, 11.2495), (48.1755, 11.2615)),
                Road("footway", "Mühlweg", (48.1800, 11.2575), (48.1772, 11.2590)),
                (line, [("kind_detail", "residential"), ("name", "Kirchgasse"), ("oneway", "yes")], [[At(48.1806, 11.2510), At(48.1766, 11.2510)]])),
            .. VectorTileFixtures.Tile("places", (VectorGeometryType.Point, [("kind", "locality"), ("name", "Musterstadt")], [[At(48.1800, 11.2530)]])),
            .. VectorTileFixtures.Tile(
                "pois",
                (VectorGeometryType.Point, [("kind", "fire_station"), ("name", "Feuerwehr Musterstadt")], [[At(48.1797, 11.2566)]]),
                (VectorGeometryType.Point, [("kind", "school"), ("name", "Grundschule Musterstadt")], [[At(48.1806, 11.2570)]]),
                (VectorGeometryType.Point, [("kind", "kindergarten"), ("name", "Kita Sonnenschein")], [[At(48.1765, 11.2525)]]),
                (VectorGeometryType.Point, [("kind", "pharmacy"), ("name", "Marien-Apotheke")], [[At(48.1791, 11.2541)]]),
                (VectorGeometryType.Point, [("kind", "bench")], [[At(48.1790, 11.2580)]])),
        ];
    }
}
