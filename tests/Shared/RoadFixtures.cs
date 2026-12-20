using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core.Map;
using Microsoft.Data.Sqlite;

namespace FwAssist.Testing;

/// <summary>
/// Made-up road graphs: points on a metre grid around a fictional Marktplatz, ways between them,
/// and <c>roads.gpkg</c> files built row by row, as lagebuch-geodata's FORMAT.md describes them.
/// </summary>
internal static class RoadFixtures
{
    // The grid's origin. One unit of X is a metre east, one of Y a metre north.
    private const double OriginLatitude = 48.17;
    private const double OriginLongitude = 11.25;

    // On GeoMath's sphere, so a metre of the grid is a metre by every distance the code measures.
    private const double MetresPerDegree = GeoMath.EarthRadiusMetres * Math.PI / 180;

    /// <summary>The point <paramref name="x"/> metres east and <paramref name="y"/> metres north of the origin.</summary>
    public static GeoPoint At(double x, double y) =>
        new(OriginLatitude + (y / MetresPerDegree), OriginLongitude + (x / (MetresPerDegree * Math.Cos(OriginLatitude * Math.PI / 180))));

    /// <summary>A straight way from node <paramref name="from"/> at <paramref name="a"/> to node <paramref name="to"/> at <paramref name="b"/>.</summary>
    public static RoadEdge Way(
        long id,
        long from,
        long to,
        (double X, double Y) a,
        (double X, double Y) b,
        bool walk = true,
        bool driveForward = true,
        bool driveBackward = true,
        string? name = null,
        string? footAccess = null,
        string? vehicleAccess = null) =>
        Way(id, from, to, [a, b], walk, driveForward, driveBackward, name, footAccess, vehicleAccess);

    /// <summary>A way along <paramref name="course"/>, from node <paramref name="from"/> to node <paramref name="to"/>.</summary>
    public static RoadEdge Way(
        long id,
        long from,
        long to,
        IReadOnlyList<(double X, double Y)> course,
        bool walk = true,
        bool driveForward = true,
        bool driveBackward = true,
        string? name = null,
        string? footAccess = null,
        string? vehicleAccess = null)
        => WayThrough(id, from, to, [.. course.Select(p => At(p.X, p.Y))], walk, driveForward, driveBackward, name, footAccess, vehicleAccess);

    /// <summary>A way through <paramref name="points"/>, from node <paramref name="from"/> to node <paramref name="to"/>.</summary>
    public static RoadEdge WayThrough(
        long id,
        long from,
        long to,
        IReadOnlyList<GeoPoint> points,
        bool walk = true,
        bool driveForward = true,
        bool driveBackward = true,
        string? name = null,
        string? footAccess = null,
        string? vehicleAccess = null) =>
        new(id, from, to, points.Zip(points.Skip(1), GeoMath.Metres).Sum(), points, walk, walk, driveForward, driveBackward, name, footAccess, vehicleAccess);

    /// <summary>
    /// A GeoPackage geometry blob of a LineString: header in little-endian with an envelope of
    /// <paramref name="envelopeCode"/> (0 none, 1 XY), then WKB in the byte order asked for.
    /// </summary>
    public static byte[] LineString(IReadOnlyList<GeoPoint> points, bool littleEndianWkb = true, int envelopeCode = 0, uint type = 2, int dimensions = 2)
    {
        var envelope = envelopeCode switch
        {
            0 => 0,
            1 => 32,
            2 or 3 => 48,
            _ => 64,
        };
        var blob = new byte[8 + envelope + 9 + (points.Count * dimensions * 8)];
        blob[0] = (byte)'G';
        blob[1] = (byte)'P';
        blob[3] = (byte)(1 | (envelopeCode << 1));
        BinaryPrimitives.WriteInt32LittleEndian(blob.AsSpan(4), 4326);
        var wkb = blob.AsSpan(8 + envelope);
        wkb[0] = littleEndianWkb ? (byte)1 : (byte)0;
        Write(wkb[1..], type, littleEndianWkb);
        Write(wkb[5..], (uint)points.Count, littleEndianWkb);
        for (var i = 0; i < points.Count; i++)
        {
            var at = wkb[(9 + (i * dimensions * 8))..];
            Write(at, points[i].Longitude, littleEndianWkb);
            Write(at[8..], points[i].Latitude, littleEndianWkb);
        }

        return blob;
    }

    /// <summary>
    /// Writes <paramref name="edges"/> as a <c>roads.gpkg</c>: the <c>nodes</c> and <c>edges</c>
    /// tables and the R*Tree, with <paramref name="blocked"/> nodes marked <c>drive_blocked</c>.
    /// <paramref name="geometry"/> may replace an edge's blob, to damage it.
    /// </summary>
    public static void WriteGraph(string path, IEnumerable<RoadEdge> edges, IEnumerable<long>? blocked = null, Func<RoadEdge, byte[]>? geometry = null)
    {
        var blockedNodes = (blocked ?? []).ToHashSet();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        Execute(connection, """
            CREATE TABLE nodes (fid INTEGER PRIMARY KEY, geom BLOB, osm TEXT NOT NULL, barrier TEXT, drive_blocked INTEGER NOT NULL);
            CREATE TABLE edges (fid INTEGER PRIMARY KEY, geom BLOB, from_node INTEGER NOT NULL, to_node INTEGER NOT NULL,
              length_m REAL NOT NULL, highway TEXT NOT NULL, name TEXT, osm TEXT NOT NULL, walk_fwd INTEGER NOT NULL,
              walk_bwd INTEGER NOT NULL, drive_fwd INTEGER NOT NULL, drive_bwd INTEGER NOT NULL, foot_access TEXT, vehicle_access TEXT);
            CREATE VIRTUAL TABLE rtree_edges_geom USING rtree(id, minx, maxx, miny, maxy);
            """);
        var written = new HashSet<long>();
        foreach (var edge in edges)
        {
            foreach (var node in new[] { edge.From, edge.To }.Where(written.Add))
            {
                Insert(connection, "INSERT INTO nodes VALUES ($fid, NULL, $osm, NULL, $blocked)", ("$fid", node), ("$osm", $"node/{node}"), ("$blocked", blockedNodes.Contains(node) ? 1 : 0));
            }

            Insert(
                connection,
                "INSERT INTO edges VALUES ($fid, $geom, $from, $to, $length, 'residential', $name, $osm, $wf, $wb, $df, $db, $fa, $va)",
                ("$fid", edge.Id),
                ("$geom", geometry?.Invoke(edge) ?? LineString(edge.Points)),
                ("$from", edge.From),
                ("$to", edge.To),
                ("$length", edge.Metres),
                ("$name", (object?)edge.Name ?? DBNull.Value),
                ("$osm", $"way/{edge.Id}"),
                ("$wf", edge.WalkForward ? 1 : 0),
                ("$wb", edge.WalkBackward ? 1 : 0),
                ("$df", edge.DriveForward ? 1 : 0),
                ("$db", edge.DriveBackward ? 1 : 0),
                ("$fa", (object?)edge.FootAccess ?? DBNull.Value),
                ("$va", (object?)edge.VehicleAccess ?? DBNull.Value));
            Insert(
                connection,
                "INSERT INTO rtree_edges_geom VALUES ($id, $minx, $maxx, $miny, $maxy)",
                ("$id", edge.Id),
                ("$minx", edge.Points.Min(p => p.Longitude)),
                ("$maxx", edge.Points.Max(p => p.Longitude)),
                ("$miny", edge.Points.Min(p => p.Latitude)),
                ("$maxy", edge.Points.Max(p => p.Latitude)));
        }
    }

    [SuppressMessage("Security", "CA2100", Justification = "Test fixture: the SQL is a constant of this file.")]
    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    [SuppressMessage("Security", "CA2100", Justification = "Test fixture: the SQL is a constant of this file; every value is bound.")]
    private static void Insert(SqliteConnection connection, string sql, params (string Name, object Value)[] values)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in values)
        {
            command.Parameters.AddWithValue(name, value);
        }

        command.ExecuteNonQuery();
    }

    private static void Write(Span<byte> at, uint value, bool little)
    {
        if (little)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(at, value);
        }
        else
        {
            BinaryPrimitives.WriteUInt32BigEndian(at, value);
        }
    }

    private static void Write(Span<byte> at, double value, bool little)
    {
        if (little)
        {
            BinaryPrimitives.WriteDoubleLittleEndian(at, value);
        }
        else
        {
            BinaryPrimitives.WriteDoubleBigEndian(at, value);
        }
    }
}
