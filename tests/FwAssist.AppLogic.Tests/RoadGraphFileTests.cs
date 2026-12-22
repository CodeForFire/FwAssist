using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Routing;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.AppLogic.Tests;

public sealed class RoadGraphFileTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("fwassist-roads-").FullName;

    private string Path_ => Path.Join(_dir, "roads.gpkg");

    private static GeoBox Window => GeoBox.Around(At(50, 0), 500);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void The_ways_in_the_window_are_read_with_their_course_flags_and_names()
    {
        var street = Way(1, 10, 11, (0, 0), (100, 0), driveForward: false, name: "Hauptstraße", vehicleAccess: "destination");
        var footway = Way(2, 11, 12, (100, 0), (100, 40), driveForward: false, driveBackward: false, footAccess: "private");
        WriteGraph(Path_, [street, footway, Way(3, 20, 21, (5000, 0), (5100, 0))]);

        var network = RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss);

        Assert.Equal([1L, 2L], network.Edges.Select(e => e.Id).Order());
        var read = network.Edges.Single(e => e.Id == 1);
        Assert.Equal(street.Points, read.Points);
        Assert.Equal(street.Metres, read.Metres, precision: 6);
        Assert.Equal((10L, 11L), (read.From, read.To));
        Assert.Equal((true, true, false, true), (read.WalkForward, read.WalkBackward, read.DriveForward, read.DriveBackward));
        Assert.Equal("Hauptstraße", read.Name);
        Assert.Equal("destination", read.VehicleAccess);
        Assert.Equal("private", network.Edges.Single(e => e.Id == 2).FootAccess);
    }

    [Fact]
    public void A_vehicle_reads_only_the_drivable_ways_and_on_foot_only_the_walkable()
    {
        WriteGraph(Path_, [
            Way(1, 10, 11, (0, 0), (100, 0)),
            Way(2, 11, 12, (100, 0), (100, 40), driveForward: false, driveBackward: false),
            Way(3, 12, 13, (100, 40), (150, 40), walk: false),
        ]);

        Assert.Equal([1L, 3L], RoadGraphFile.Read(Path_, Window, Fortbewegung.Fahrzeug).Edges.Select(e => e.Id).Order());
        Assert.Equal([1L, 2L], RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss).Edges.Select(e => e.Id).Order());
    }

    [Fact]
    public void A_bollard_is_read_as_a_node_a_vehicle_cannot_pass()
    {
        WriteGraph(Path_, [Way(1, 10, 11, (0, 0), (100, 0)), Way(2, 11, 12, (100, 0), (200, 0))], blocked: [11]);

        var network = RoadGraphFile.Read(Path_, Window, Fortbewegung.Fahrzeug);

        Assert.True(network.Blocked[network.NodeOf(11)]);
        Assert.False(network.Blocked[network.NodeOf(10)]);
    }

    [Fact]
    public void A_way_whose_geometry_is_damaged_is_left_out_and_the_rest_read()
    {
        WriteGraph(
            Path_,
            [Way(1, 10, 11, (0, 0), (100, 0)), Way(2, 11, 12, (100, 0), (200, 0))],
            geometry: e => e.Id == 2 ? [(byte)'G', (byte)'P', 0, 1, 0, 0, 0, 0, 1, 2] : LineString(e.Points));

        Assert.Equal([1L], RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss).Edges.Select(e => e.Id));
    }

    [Fact]
    public void A_window_with_more_ways_than_the_cap_is_refused()
    {
        WriteGraph(Path_, Enumerable.Range(0, 3).Select(i => Way(i, i, i + 1, (i * 10.0, 0), ((i + 1) * 10.0, 0))));

        var e = Assert.Throws<RegionPackException>(() => RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss, maxEdges: 2, CancellationToken.None));

        Assert.Equal(RoadGraphFile.TooLargeText, e.Message);
    }

    [Theory]
    [InlineData("this is no database")]
    [InlineData("")]
    public void A_file_that_is_no_database_is_reported_as_damaged(string content)
    {
        File.WriteAllText(Path_, content);

        var e = Assert.Throws<RegionPackException>(() => RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss));

        Assert.Equal(RoadGraphFile.DamagedText, e.Message);
    }

    [Fact]
    public void A_missing_file_is_reported_as_damaged() =>
        Assert.Equal(RoadGraphFile.DamagedText, Assert.Throws<RegionPackException>(() => RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss)).Message);

    // A name in the window must never reach the SQL text: it is bound, so an apostrophe is just a letter.
    [Fact]
    public void A_name_with_sql_in_it_is_read_as_text()
    {
        WriteGraph(Path_, [Way(1, 10, 11, (0, 0), (100, 0), name: "'; DROP TABLE edges; --")]);

        Assert.Equal("'; DROP TABLE edges; --", Assert.Single(RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss).Edges).Name);
        Assert.Single(RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss).Edges);
    }

    [Fact]
    public void Reading_does_not_change_the_file()
    {
        WriteGraph(Path_, [Way(1, 10, 11, (0, 0), (100, 0))]);
        var before = File.ReadAllBytes(Path_);

        RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss);

        Assert.Equal(before, File.ReadAllBytes(Path_));
        Assert.Equal(["roads.gpkg"], Directory.GetFiles(_dir).Select(Path.GetFileName));
    }

    // A bollard at the end of a way, where no other way begins, is still a bollard.
    [Fact]
    public void A_bollard_at_the_far_end_of_a_way_is_read_as_one()
    {
        WriteGraph(Path_, [Way(1, 10, 11, (0, 0), (100, 0)), Way(2, 11, 12, (100, 0), (200, 0))], blocked: [12]);

        var network = RoadGraphFile.Read(Path_, Window, Fortbewegung.Fahrzeug);

        Assert.True(network.Blocked[network.NodeOf(12)]);
        Assert.False(network.Blocked[network.NodeOf(11)]);
    }

    [Theory]
    [InlineData("UPDATE edges SET length_m = 0 WHERE fid = 2")]
    [InlineData("UPDATE edges SET length_m = -5 WHERE fid = 2")]
    [InlineData("UPDATE edges SET length_m = 100001 WHERE fid = 2")]
    [InlineData("UPDATE edges SET length_m = 'lang' WHERE fid = 2")]
    [InlineData("UPDATE edges SET from_node = 'elf' WHERE fid = 2")]
    [InlineData("UPDATE edges SET to_node = 'zwölf' WHERE fid = 2")]
    [InlineData("UPDATE edges SET walk_fwd = 2 WHERE fid = 2")]
    [InlineData("UPDATE edges SET walk_bwd = 'ja' WHERE fid = 2")]
    [InlineData("UPDATE edges SET drive_fwd = -1 WHERE fid = 2")]
    [InlineData("UPDATE edges SET drive_bwd = 3 WHERE fid = 2")]
    [InlineData("UPDATE edges SET geom = 'GP' WHERE fid = 2")]
    [InlineData("UPDATE edges SET geom = NULL WHERE fid = 2")]
    [InlineData("UPDATE edges SET geom = zeroblob(400000) WHERE fid = 2")]
    public void A_way_whose_values_make_no_sense_is_left_out_and_the_rest_read(string damage)
    {
        WriteGraph(Path_, [Way(1, 10, 11, (0, 0), (100, 0)), Way(2, 11, 12, (100, 0), (200, 0))]);
        Damage(damage);

        Assert.Equal([1L], RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss).Edges.Select(e => e.Id));
    }

    [Fact]
    public void A_way_up_to_the_longest_an_edge_may_be_is_read()
    {
        WriteGraph(Path_, [Way(1, 10, 11, (0, 0), (100, 0))]);
        Damage("UPDATE edges SET length_m = 100000 WHERE fid = 1");

        Assert.Equal(RoadGraphFile.MaxEdgeMetres, Assert.Single(RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss).Edges).Metres, precision: 0);
    }

    [Fact]
    public void A_name_too_long_for_a_street_is_read_as_none()
    {
        WriteGraph(Path_, [Way(1, 10, 11, (0, 0), (100, 0), name: new string('a', 201))]);

        Assert.Null(Assert.Single(RoadGraphFile.Read(Path_, Window, Fortbewegung.ZuFuss).Edges).Name);
    }

    // Applies one damage to the test's file, as a broken or hostile build of the graph would.
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "CA2100", Justification = "Test: the SQL is an InlineData constant of this file.")]
    private void Damage(string sql)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Path_};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
