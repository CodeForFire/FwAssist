using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core.Map;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.AppLogic.Tests;

public class RouterTests
{
    // A block 100 m wide and 50 m deep: A (0,0), B (100,0), C (100,50), D (0,50), with M at (100,40)
    // on its east side. From A to M it is 140 m by B and 160 m by D.
    private static RoadEdge[] Block(bool abOneWayBackwards = false) =>
    [
        Way(1, 1, 2, (0, 0), (100, 0), driveForward: !abOneWayBackwards),
        Way(2, 2, 5, (100, 0), (100, 40)),
        Way(3, 5, 3, (100, 40), (100, 50)),
        Way(4, 3, 4, (100, 50), (0, 50)),
        Way(5, 4, 1, (0, 50), (0, 0)),
    ];

    [Fact]
    public void On_foot_the_route_takes_the_shorter_way_round_the_block()
    {
        var route = Router.Find(new RoadNetwork(Block()), At(-3, 0), At(100, 40), Fortbewegung.ZuFuss);

        Assert.NotNull(route);
        Assert.Equal(143, route.Metres, precision: 0);
        Assert.Equal(0, route.RestMetres, precision: 0);
        Assert.Contains(route.Points, p => GeoMath.Metres(p, At(100, 0)) < 0.1);
        Assert.Equal(At(-3, 0), route.Points[0]);
    }

    [Fact]
    public void A_vehicle_keeps_to_a_one_way_street_that_walking_ignores()
    {
        var network = new RoadNetwork(Block(abOneWayBackwards: true));

        Assert.Equal(140, Router.Find(network, At(0, 0), At(100, 40), Fortbewegung.ZuFuss)?.Metres ?? 0, precision: 0);
        Assert.Equal(160, Router.Find(network, At(0, 0), At(100, 40), Fortbewegung.Fahrzeug)?.Metres ?? 0, precision: 0);
    }

    [Fact]
    public void A_footway_is_walked_but_not_driven()
    {
        var network = new RoadNetwork([.. Block(), Way(6, 1, 5, (0, 0), (100, 40), driveForward: false, driveBackward: false)]);

        Assert.Equal(Math.Sqrt((100 * 100) + (40 * 40)), Router.Find(network, At(0, 0), At(100, 40), Fortbewegung.ZuFuss)?.Metres ?? 0, precision: 0);
        Assert.Equal(140, Router.Find(network, At(0, 0), At(100, 40), Fortbewegung.Fahrzeug)?.Metres ?? 0, precision: 0);
    }

    // #60: by vehicle the route ends where the last drivable way comes closest to the hydrant; the
    // rest is on foot.
    [Fact]
    public void A_vehicle_route_ends_where_the_drivable_ways_come_closest_and_the_rest_is_on_foot()
    {
        var network = new RoadNetwork([
            Way(1, 1, 2, (0, 0), (100, 0)),
            Way(2, 2, 3, (100, 0), (100, 60), driveForward: false, driveBackward: false),
        ]);

        var byVehicle = Router.Find(network, At(0, 0), At(100, 60), Fortbewegung.Fahrzeug);
        var onFoot = Router.Find(network, At(0, 0), At(100, 60), Fortbewegung.ZuFuss);

        Assert.NotNull(byVehicle);
        Assert.Equal(100, byVehicle.Metres, precision: 0);
        Assert.Equal(60, byVehicle.RestMetres, precision: 0);
        Assert.Equal(160, byVehicle.TotalMetres, precision: 0);
        Assert.True(GeoMath.Metres(byVehicle.Points[^1], At(100, 0)) < 0.1);
        Assert.Equal(160, onFoot?.Metres ?? 0, precision: 0);
        Assert.Equal(0, onFoot?.RestMetres ?? 1, precision: 0);
    }

    // A bollard at B, on the straight way from A to C; the detour by D is 200 m.
    private static RoadNetwork Bollard() => new(
        [
            Way(1, 1, 2, (0, 0), (100, 0)),
            Way(2, 2, 3, (100, 0), (200, 0)),
            Way(3, 1, 4, (0, 0), (100, 50)),
            Way(4, 4, 3, (100, 50), (200, 0)),
        ],
        driveBlockedNodes: [2]);

    [Fact]
    public void A_vehicle_does_not_pass_a_bollard_but_walking_does()
    {
        Assert.Equal(200, Router.Find(Bollard(), At(0, 0), At(200, 0), Fortbewegung.ZuFuss)?.Metres ?? 0, precision: 0);
        Assert.True(Math.Abs((2 * Math.Sqrt((100 * 100) + (50 * 50))) - (Router.Find(Bollard(), At(0, 0), At(200, 0), Fortbewegung.Fahrzeug)?.Metres ?? 0)) < 1);
    }

    [Fact]
    public void A_vehicle_may_end_at_a_bollard() =>
        Assert.Equal(100, Router.Find(Bollard(), At(0, 0), At(100, 0), Fortbewegung.Fahrzeug)?.Metres ?? 0, precision: 0);

    [Fact]
    public void Start_and_destination_on_the_same_way_take_the_stretch_between_them()
    {
        var route = Router.Find(new RoadNetwork([Way(1, 1, 2, (0, 0), (100, 0), name: "Hauptstraße")]), At(20, 3), At(70, -2), Fortbewegung.ZuFuss);

        Assert.NotNull(route);
        Assert.Equal(53, route.Metres, precision: 0);
        Assert.Equal(2, route.RestMetres, precision: 0);
        Assert.Equal([Abbiegung.Start, Abbiegung.Ziel], route.Steps.Select(s => s.Kind));
        Assert.Equal("Hauptstraße", route.Steps[0].Street);
    }

    [Fact]
    public void A_one_way_street_is_not_driven_back_to_a_destination_behind_the_start()
    {
        var network = new RoadNetwork([Way(1, 1, 2, (0, 0), (100, 0), driveBackward: false)]);

        Assert.Null(Router.Find(network, At(70, 0), At(20, 0), Fortbewegung.Fahrzeug));
        Assert.NotNull(Router.Find(network, At(70, 0), At(20, 0), Fortbewegung.ZuFuss));
    }

    [Fact]
    public void A_start_or_destination_far_from_every_way_has_no_route_on_foot()
    {
        var network = new RoadNetwork(Block());

        Assert.Null(Router.Find(network, At(50, 400), At(100, 40), Fortbewegung.ZuFuss));
        Assert.Null(Router.Find(network, At(0, 0), At(50, 400), Fortbewegung.ZuFuss));
    }

    [Fact]
    public void A_destination_on_a_way_not_connected_to_the_start_has_no_route()
    {
        var network = new RoadNetwork([Way(1, 1, 2, (0, 0), (100, 0)), Way(2, 3, 4, (0, 60), (100, 60))]);

        Assert.Null(Router.Find(network, At(0, 0), At(50, 60), Fortbewegung.ZuFuss));
    }

    [Fact]
    public void An_empty_network_has_no_route()
    {
        var network = new RoadNetwork([]);

        Assert.True(network.IsEmpty);
        Assert.Null(Router.Find(network, At(0, 0), At(50, 0), Fortbewegung.ZuFuss));
    }

    [Fact]
    public void Destinations_beyond_the_limit_get_no_route_and_the_rest_do()
    {
        var network = new RoadNetwork([Way(1, 1, 2, (0, 0), (100, 0)), Way(2, 2, 3, (100, 0), (400, 0))]);

        var routes = Router.FindMany(network, At(0, 0), [At(90, 0), At(300, 0), At(110, 0)], Fortbewegung.ZuFuss, maxMetres: 120);

        Assert.Equal(90, routes[0]?.Metres ?? 0, precision: 0);
        Assert.Null(routes[1]);
        Assert.Equal(110, routes[2]?.Metres ?? 0, precision: 0);
    }

    // Heading east along the Hauptstraße, then north into the Bahnhofstraße: a left turn.
    [Fact]
    public void A_turn_into_another_street_is_a_step_with_its_name()
    {
        var network = new RoadNetwork([
            Way(1, 1, 2, (0, 0), (100, 0), name: "Hauptstraße"),
            Way(2, 2, 3, (100, 0), (100, 80), name: "Bahnhofstraße"),
        ]);

        var route = Router.Find(network, At(0, 0), At(100, 80), Fortbewegung.ZuFuss);

        Assert.NotNull(route);
        Assert.Equal(
            [(Abbiegung.Start, "Hauptstraße"), (Abbiegung.Links, "Bahnhofstraße"), (Abbiegung.Ziel, null)],
            route.Steps.Select(s => (s.Kind, s.Street)));
        Assert.Equal(100, route.Steps[1].AtMetres, precision: 0);
        Assert.Equal(180, route.Steps[2].AtMetres, precision: 0);
    }

    [Theory]
    [InlineData(100, -80, Abbiegung.Rechts)]
    [InlineData(200, 60, Abbiegung.LeichtLinks)]
    [InlineData(200, -60, Abbiegung.LeichtRechts)]
    [InlineData(0, 30, Abbiegung.ScharfLinks)]
    [InlineData(0, -30, Abbiegung.ScharfRechts)]
    [InlineData(0, 1, Abbiegung.Wenden)]
    [InlineData(200, 1, Abbiegung.Geradeaus)]
    public void Each_turn_is_named_by_its_angle(double x, double y, Abbiegung expected)
    {
        var network = new RoadNetwork([
            Way(1, 1, 2, (0, 0), (100, 0), name: "Hauptstraße"),
            Way(2, 2, 3, (100, 0), (x, y), name: "Bahnhofstraße"),
        ]);

        Assert.Equal(expected, Router.Find(network, At(0, 0), At(x, y), Fortbewegung.ZuFuss)?.Steps[1].Kind);
    }

    [Fact]
    public void A_bend_along_the_same_street_is_no_step()
    {
        var network = new RoadNetwork([
            Way(1, 1, 2, (0, 0), (100, 0), name: "Hauptstraße"),
            Way(2, 2, 3, (100, 0), (180, 40), name: "Hauptstraße"),
            Way(3, 3, 4, (180, 40), (260, 40)),
        ]);

        var route = Router.Find(network, At(0, 0), At(260, 40), Fortbewegung.ZuFuss);

        Assert.Equal([Abbiegung.Start, Abbiegung.Ziel], route?.Steps.Select(s => s.Kind));
    }

    [Fact]
    public void A_course_with_bends_is_followed_point_by_point()
    {
        var network = new RoadNetwork([Way(1, 1, 2, [(0, 0), (50, 20), (100, 0)])]);

        var route = Router.Find(network, At(0, 0), At(100, 0), Fortbewegung.ZuFuss);

        Assert.NotNull(route);
        Assert.Contains(route.Points, p => GeoMath.Metres(p, At(50, 20)) < 0.1);
        Assert.Equal(2 * Math.Sqrt((50 * 50) + (20 * 20)), route.Metres, precision: 0);
    }

    [Fact]
    public void Restrictions_on_the_ways_used_are_named_once_each_for_the_mode_that_travels()
    {
        var network = new RoadNetwork([
            Way(1, 1, 2, (0, 0), (100, 0), vehicleAccess: "private"),
            Way(2, 2, 3, (100, 0), (200, 0), vehicleAccess: "private", footAccess: "destination"),
        ]);

        Assert.Equal(["private"], Router.Find(network, At(0, 0), At(200, 0), Fortbewegung.Fahrzeug)?.Restrictions);
        Assert.Equal(["destination"], Router.Find(network, At(0, 0), At(200, 0), Fortbewegung.ZuFuss)?.Restrictions);
    }

    [Fact]
    public void A_way_without_a_course_or_a_length_is_left_out_of_the_network()
    {
        var network = new RoadNetwork([
            new RoadEdge(1, 1, 2, 100, [At(0, 0)], true, true, true, true),
            new RoadEdge(2, 1, 2, 0, [At(0, 0), At(100, 0)], true, true, true, true),
            new RoadEdge(3, 1, 2, double.NaN, [At(0, 0), At(100, 0)], true, true, true, true),
        ]);

        Assert.True(network.IsEmpty);
    }

    [Fact]
    public void A_box_around_a_point_reaches_as_far_to_every_side()
    {
        var box = GeoBox.Around(At(0, 0), 2000);

        Assert.True(Math.Abs(box.SpanMetres - 4000) <= 10);
        Assert.True(box.Contains(At(1990, -1990)));
        Assert.False(box.Contains(At(2010, 0)));
    }

    [Fact]
    public void A_box_spanning_two_points_covers_both_with_the_margin()
    {
        var box = GeoBox.Spanning(At(0, 0), At(5000, 3000), 500);

        Assert.True(box.Contains(At(-490, -490)));
        Assert.True(box.Contains(At(5490, 3490)));
        Assert.True(Math.Abs(box.SpanMetres - 6000) <= 10);
    }

    private static void SameCourse(IReadOnlyList<GeoPoint> expected, IReadOnlyList<GeoPoint> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.True(GeoMath.Metres(expected[i], actual[i]) < 0.1, $"Point {i} is {GeoMath.Metres(expected[i], actual[i]):F1} m off.");
        }
    }

    // The second way is drawn from its far end, so it is walked backwards, bends and all.
    [Fact]
    public void The_course_runs_point_by_point_in_the_order_walked_whichever_way_each_way_is_drawn()
    {
        var network = new RoadNetwork([
            Way(1, 1, 2, [(0, 0), (40, 10), (100, 0)]),
            Way(2, 3, 2, [(100, 120), (130, 80), (110, 40), (100, 0)]),
        ]);

        var route = Router.Find(network, At(20, 5), At(115, 100), Fortbewegung.ZuFuss);

        Assert.NotNull(route);
        SameCourse([At(20, 5), At(40, 10), At(100, 0), At(110, 40), At(130, 80), At(115, 100)], route.Points);
    }

    [Fact]
    public void Part_of_a_way_with_bends_is_cut_at_both_ends_and_keeps_the_bends_between()
    {
        var network = new RoadNetwork([Way(1, 1, 2, [(0, 0), (30, 0), (60, 0), (90, 0)])]);

        var forward = Router.Find(network, At(15, 0), At(75, 0), Fortbewegung.ZuFuss);
        var back = Router.Find(network, At(75, 0), At(15, 0), Fortbewegung.ZuFuss);

        Assert.NotNull(forward);
        Assert.NotNull(back);
        SameCourse([At(15, 0), At(30, 0), At(60, 0), At(75, 0)], forward.Points);
        SameCourse([At(75, 0), At(60, 0), At(30, 0), At(15, 0)], back.Points);
        Assert.Equal(60, back.Metres, precision: 1);
    }

    // The destination lies on a way whose near end is its To node.
    [Fact]
    public void A_destination_reached_from_the_far_end_of_its_way_counts_only_the_part_walked()
    {
        var network = new RoadNetwork([
            Way(1, 1, 2, (0, 0), (100, 0)),
            Way(2, 3, 2, (100, 100), (100, 0)),
        ]);

        Assert.Equal(130, Router.Find(network, At(0, 0), At(100, 30), Fortbewegung.ZuFuss)?.Metres ?? 0, precision: 1);
    }

    // The start lies on a way that has to be walked back to its From node.
    [Fact]
    public void A_start_walked_back_to_the_beginning_of_its_way_counts_only_the_part_walked()
    {
        var network = new RoadNetwork([
            Way(1, 1, 2, (0, 0), (100, 0)),
            Way(2, 1, 3, (0, 0), (0, 50)),
        ]);

        Assert.Equal(120, Router.Find(network, At(70, 0), At(0, 50), Fortbewegung.ZuFuss)?.Metres ?? 0, precision: 1);
    }

    [Fact]
    public void A_destination_behind_the_start_on_the_same_way_is_walked_back()
    {
        var route = Router.Find(new RoadNetwork([Way(1, 1, 2, (0, 0), (100, 0))]), At(70, 0), At(20, 0), Fortbewegung.ZuFuss);

        Assert.Equal(50, route?.Metres ?? 0, precision: 1);
        SameCourse([At(70, 0), At(20, 0)], route?.Points ?? []);
    }

    [Fact]
    public void The_stretch_from_the_start_to_its_way_counts_against_the_limit()
    {
        var network = new RoadNetwork([Way(1, 1, 2, (0, 0), (200, 0))]);

        Assert.Null(Router.FindMany(network, At(0, 40), [At(90, 0)], Fortbewegung.ZuFuss, maxMetres: 120)[0]);
        Assert.Equal(130, Router.FindMany(network, At(0, 40), [At(90, 0)], Fortbewegung.ZuFuss, maxMetres: 140)[0]?.Metres ?? 0, precision: 1);
    }

    // On foot a hydrant further than MaxSnapMetres from every way has no route; by vehicle the crew
    // gets out where the road comes closest, however far that is.
    [Fact]
    public void A_vehicle_reaches_a_destination_far_from_every_road_as_close_as_the_road_comes()
    {
        var network = new RoadNetwork([Way(1, 1, 2, (0, 0), (100, 0))]);

        var route = Router.Find(network, At(0, 0), At(50, 400), Fortbewegung.Fahrzeug);

        Assert.NotNull(route);
        Assert.Equal(50, route.Metres, precision: 1);
        Assert.Equal(400, route.RestMetres, precision: 0);
    }

    [Fact]
    public void A_vehicle_starts_on_the_nearest_road_not_on_a_nearer_footway()
    {
        var network = new RoadNetwork([
            Way(1, 1, 2, (0, 5), (100, 5), driveForward: false, driveBackward: false),
            Way(2, 3, 4, (0, -30), (100, -30)),
        ]);

        var route = Router.Find(network, At(50, 0), At(90, -30), Fortbewegung.Fahrzeug);

        Assert.NotNull(route);
        Assert.Equal(70, route.Metres, precision: 1);
    }

    [Fact]
    public void A_way_walkable_one_way_only_is_walked_that_way_only()
    {
        var edge = new RoadEdge(1, 1, 2, 100, [At(0, 0), At(100, 0)], WalkForward: true, WalkBackward: false, DriveForward: false, DriveBackward: true);

        Assert.True(edge.Allows(Fortbewegung.ZuFuss, forward: true));
        Assert.False(edge.Allows(Fortbewegung.ZuFuss, forward: false));
        Assert.False(edge.Allows(Fortbewegung.Fahrzeug, forward: true));
        Assert.True(edge.Allows(Fortbewegung.Fahrzeug, forward: false));
    }

    [Theory]
    [InlineData(-2001, 0)]
    [InlineData(2001, 0)]
    [InlineData(0, -2001)]
    [InlineData(0, 2001)]
    public void A_point_beyond_any_side_of_a_box_is_outside_it(double x, double y) =>
        Assert.False(GeoBox.Around(At(0, 0), 2000).Contains(At(x, y)));

    [Fact]
    public void The_distance_to_a_way_counts_only_ways_the_mode_may_use()
    {
        // A footpath 10 m away, a street 40 m away.
        var network = new RoadNetwork(
        [
            Way(1, 1, 2, (0, 0), (100, 0), driveForward: false, driveBackward: false),
            Way(2, 3, 4, (0, 50), (100, 50)),
        ]);

        Assert.Equal(10, Router.MetresToWay(network, At(50, 10), Fortbewegung.ZuFuss) ?? -1, precision: 1);
        Assert.Equal(40, Router.MetresToWay(network, At(50, 10), Fortbewegung.Fahrzeug) ?? -1, precision: 1);
    }

    [Fact]
    public void Far_from_every_way_there_is_no_distance()
    {
        var network = new RoadNetwork([Way(1, 1, 2, (0, 0), (100, 0))]);

        Assert.Null(Router.MetresToWay(network, At(50, Router.MaxSnapMetres + 50), Fortbewegung.ZuFuss));
    }
}
