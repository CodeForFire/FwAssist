using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.Sqlite;

namespace FwAssist.AppLogic.Services.Map.Routing;

/// <summary>
/// Reads one window of a Kartenpaket's road graph, <c>roads.gpkg</c> (lagebuch-geodata FORMAT.md,
/// "The road graph"), through its R*Tree, with plain SQL and without SpatiaLite.
/// </summary>
/// <remarks>
/// The file came from the network. It is opened read-only, every value is bound as a parameter,
/// the edges read are capped, and an edge whose geometry, length or flags make no sense is left out
/// rather than trusted. A file that is no road graph is reported, never half read.
/// </remarks>
public static class RoadGraphFile
{
    /// <summary>A window with more usable edges than this is too large to route in on a phone.</summary>
    public const int MaxEdges = 400_000;

    /// <summary>No edge between two nodes is longer than this, in metres.</summary>
    public const double MaxEdgeMetres = 100_000;

    /// <summary>A geometry blob larger than this is no way piece.</summary>
    public const int MaxGeometryBytes = 64 + 9 + (GeoPackageGeometry.MaxPoints * 4 * sizeof(double));

    public const string DamagedText = "Das Straßennetz des Kartenpakets ist beschädigt. Unter Einstellungen → Kartenpakete neu laden.";

    public const string TooLargeText = "Der Ausschnitt des Straßennetzes ist zu groß für eine Route.";

    // Only the edges the mode may use; which of the two is a compile-time choice, never input.
    private const string Columns = """
        SELECT e.fid, e.from_node, e.to_node, e.length_m, e.walk_fwd, e.walk_bwd, e.drive_fwd, e.drive_bwd,
               e.name, e.foot_access, e.vehicle_access, e.geom, nf.drive_blocked, nt.drive_blocked
        FROM rtree_edges_geom r
        JOIN edges e ON e.fid = r.id
        JOIN nodes nf ON nf.fid = e.from_node
        JOIN nodes nt ON nt.fid = e.to_node
        WHERE r.maxx >= $west AND r.minx <= $east AND r.maxy >= $south AND r.miny <= $north
        """;

    private const string WalkQuery = Columns + " AND (e.walk_fwd = 1 OR e.walk_bwd = 1) LIMIT $limit";

    private const string DriveQuery = Columns + " AND (e.drive_fwd = 1 OR e.drive_bwd = 1) LIMIT $limit";

    /// <summary>The edges inside <paramref name="window"/> that <paramref name="mode"/> may use.</summary>
    /// <exception cref="RegionPackException">The file is no road graph, or the window holds too many edges.</exception>
    public static RoadNetwork Read(string path, GeoBox window, Fortbewegung mode, CancellationToken cancellationToken = default) =>
        Read(path, window, mode, MaxEdges, cancellationToken);

    [SuppressMessage("Security", "CA2100", Justification = "The command text is one of two compile-time constants, chosen by an enum; every value is bound as a parameter.")]
    internal static RoadNetwork Read(string path, GeoBox window, Fortbewegung mode, int maxEdges, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(window);
        if (!File.Exists(path))
        {
            throw new RegionPackException(DamagedText);
        }

        var edges = new List<RoadEdge>();
        var blocked = new HashSet<long>();
        try
        {
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = path,
                Mode = SqliteOpenMode.ReadOnly,

                // A pooled handle would keep the file open after the read, and so keep a pack that
                // is being replaced or deleted locked on some platforms.
                Pooling = false,
            }.ToString());
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = mode == Fortbewegung.ZuFuss ? WalkQuery : DriveQuery;
            command.Parameters.AddWithValue("$west", window.West);
            command.Parameters.AddWithValue("$east", window.East);
            command.Parameters.AddWithValue("$south", window.South);
            command.Parameters.AddWithValue("$north", window.North);
            command.Parameters.AddWithValue("$limit", maxEdges + 1);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (edges.Count == maxEdges)
                {
                    throw new RegionPackException(TooLargeText);
                }

                if (Edge(reader) is { } edge)
                {
                    edges.Add(edge);
                    if (Flag(reader, 12) == true)
                    {
                        blocked.Add(edge.From);
                    }

                    if (Flag(reader, 13) == true)
                    {
                        blocked.Add(edge.To);
                    }
                }
            }
        }
        catch (SqliteException e)
        {
            throw new RegionPackException(DamagedText, e);
        }

        return new RoadNetwork(edges, blocked);
    }

    // One row as an edge, or null when its values make no sense.
    private static RoadEdge? Edge(SqliteDataReader row)
    {
        if (row.IsDBNull(0) || row.IsDBNull(1) || row.IsDBNull(2) || row.IsDBNull(3) || row.IsDBNull(11)
            || row.GetFieldType(0) != typeof(long) || row.GetFieldType(1) != typeof(long) || row.GetFieldType(2) != typeof(long)
            || (row.GetFieldType(3) != typeof(double) && row.GetFieldType(3) != typeof(long))
            || row.GetFieldType(11) != typeof(byte[]))
        {
            return null;
        }

        var metres = row.GetDouble(3);
        using var bytes = row.GetStream(11);
        if (!double.IsFinite(metres) || metres <= 0 || metres > MaxEdgeMetres || bytes.Length > MaxGeometryBytes)
        {
            return null;
        }

        var blob = new byte[bytes.Length];
        bytes.ReadExactly(blob);
        if (!GeoPackageGeometry.TryReadLineString(blob, out var points)
            || Flag(row, 4) is not { } walkForward || Flag(row, 5) is not { } walkBackward
            || Flag(row, 6) is not { } driveForward || Flag(row, 7) is not { } driveBackward)
        {
            return null;
        }

        return new RoadEdge(
            row.GetInt64(0),
            row.GetInt64(1),
            row.GetInt64(2),
            metres,
            points,
            walkForward,
            walkBackward,
            driveForward,
            driveBackward,
            Text(row, 8),
            Text(row, 9),
            Text(row, 10));
    }

    // A 0 or 1 column; null for anything else.
    private static bool? Flag(SqliteDataReader row, int column)
    {
        if (row.IsDBNull(column) || row.GetFieldType(column) != typeof(long))
        {
            return null;
        }

        return row.GetInt64(column) switch
        {
            0 => false,
            1 => true,
            _ => null,
        };
    }

    // A short text column; null when missing, empty or too long to be a street name.
    private static string? Text(SqliteDataReader row, int column) =>
        row.IsDBNull(column) || row.GetFieldType(column) != typeof(string) || row.GetString(column) is not { Length: > 0 and <= 200 } text
            ? null
            : text;
}
