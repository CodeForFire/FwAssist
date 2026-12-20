using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core.Map;
using FwAssist.Testing;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.Helpers.Hydranten.Tests;

// With a way search the Richtungspfeil follows the way on foot, not the Luftlinie (#60).
public sealed class RichtungspfeilWegTests
{
    // East 100 m along the Musterstraße, then left 80 m up the Bahnhofstraße to the hydrant.
    private static readonly WaterPoint Hydrant = new(At(100, 80), WaterPointKind.Hydrant, string.Empty);

    private static readonly RoadNetwork Strassen = new([
        Way(1, 1, 2, (0, 0), (100, 0), name: "Musterstraße"),
        Way(2, 2, 3, (100, 0), (100, 80), name: "Bahnhofstraße"),
    ]);

    private readonly FakeLocationSource _location = new();
    private readonly FakeCompass _compass = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakeScreenReader _reader = new();
    private readonly FakeAttentionSignal _signal = new();
    private readonly List<GeoPoint> _searches = [];

    private Func<GeoPoint, CancellationToken, Task<Wegsuche>> Wegfinder(Wegsuche? immer = null, TaskCompletionSource? gate = null) =>
        async (from, _) =>
        {
            _searches.Add(from);
            if (gate is not null)
            {
                await gate.Task;
            }

            return immer ?? new Wegsuche(Router.Find(Strassen, from, Hydrant.Position, Fortbewegung.ZuFuss));
        };

    private async Task<RichtungspfeilViewModel> Running(Func<GeoPoint, CancellationToken, Task<Wegsuche>>? wegfinder = null)
    {
        var pfeil = new RichtungspfeilViewModel(Hydrant, _location, _compass, _time, _signal, _reader, wegfinder: wegfinder ?? Wegfinder());
        await pfeil.StartAsync();
        _compass.Turn(0);
        return pfeil;
    }

    private async Task Move(RichtungspfeilViewModel pfeil, double x, double y)
    {
        _location.Move(At(x, y), _time.GetUtcNow());
        await pfeil.Suche;
    }

    [Fact]
    public async Task The_first_fix_searches_the_way_and_the_arrow_points_along_it()
    {
        var pfeil = await Running();

        await Move(pfeil, 0, 0);

        Assert.Equal([At(0, 0)], _searches);
        Assert.NotNull(pfeil.Weg);
        Assert.Equal(90, pfeil.ArrowAngle, precision: 0);
        Assert.Equal("Richtung O (90°)", pfeil.DirectionText);
        Assert.Equal("180 m", pfeil.DistanceText);
        Assert.Equal("Luftlinie 128 m", pfeil.LuftlinieText);
        Assert.Null(pfeil.Hinweis);
    }

    [Fact]
    public async Task The_arrow_points_at_a_spot_ahead_on_the_way_and_round_the_corner_before_it()
    {
        var pfeil = await Running();
        await Move(pfeil, 0, 0);

        await Move(pfeil, 90, 0);

        // 25 m ahead is 15 m up the Bahnhofstraße.
        Assert.Equal(Peilung.Grad(At(90, 0), At(100, 15)), pfeil.Bearing ?? 0, precision: 0);
        Assert.Equal("90 m", pfeil.DistanceText);
    }

    [Fact]
    public async Task The_next_turn_is_named_with_its_distance_and_said_once()
    {
        var pfeil = await Running();
        await Move(pfeil, 0, 0);
        Assert.Equal("In 100 m links, Bahnhofstraße", pfeil.SchrittText);

        await Move(pfeil, 40, 0);
        Assert.Equal("In 60 m links, Bahnhofstraße", pfeil.SchrittText);
        await Move(pfeil, 88, 0);
        Assert.Equal("In 12 m links, Bahnhofstraße", pfeil.SchrittText);

        Assert.Equal(1, _reader.Said.Count(s => s == "Als Nächstes links, Bahnhofstraße"));
        Assert.DoesNotContain(_reader.Said, s => s.Contains(" m", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Past_the_last_turn_no_turn_is_named()
    {
        var pfeil = await Running();
        await Move(pfeil, 0, 0);

        await Move(pfeil, 100, 30);

        Assert.Null(pfeil.NaechsterSchritt);
        Assert.Null(pfeil.SchrittText);
        Assert.Equal("50 m", pfeil.DistanceText);
        Assert.Equal(0, pfeil.ArrowAngle, precision: 0);
    }

    [Fact]
    public async Task Off_the_way_twice_in_a_row_searches_it_again_from_there()
    {
        var pfeil = await Running();
        await Move(pfeil, 0, 0);

        await Move(pfeil, 50, 60);
        Assert.Single(_searches);
        await Move(pfeil, 50, 62);

        Assert.Equal(2, _searches.Count);
        Assert.Equal(At(50, 62), pfeil.Weg?.Points[0]);
    }

    [Fact]
    public async Task One_stray_fix_off_the_way_does_not_search_again()
    {
        var pfeil = await Running();
        await Move(pfeil, 0, 0);

        await Move(pfeil, 50, 60);
        await Move(pfeil, 55, 2);
        await Move(pfeil, 60, 60);

        Assert.Single(_searches);
    }

    [Fact]
    public async Task Arriving_is_judged_by_the_luftlinie_to_the_hydrant()
    {
        var pfeil = await Running();
        await Move(pfeil, 0, 0);

        await Move(pfeil, 100, 74);

        Assert.True(pfeil.IsArrived);
        Assert.Equal(1, _signal.Played);
    }

    [Fact]
    public async Task Without_the_road_graph_the_arrow_points_in_luftlinie_says_why_and_does_not_search_again()
    {
        var pfeil = await Running(Wegfinder(new Wegsuche(null, HydrantenkarteViewModel.PfeilOhneStrassennetzText)));

        await Move(pfeil, 0, 0);
        await Move(pfeil, 0, 200);

        Assert.Null(pfeil.Weg);
        Assert.Equal(HydrantenkarteViewModel.PfeilOhneStrassennetzText, pfeil.Hinweis);
        Assert.Equal(Peilung.Grad(At(0, 200), Hydrant.Position), pfeil.Bearing ?? 0, precision: 0);
        Assert.Null(pfeil.LuftlinieText);
        Assert.Null(pfeil.SchrittText);
        Assert.Single(_searches);
    }

    [Fact]
    public async Task Where_no_way_is_found_it_searches_again_once_the_phone_has_moved_on()
    {
        var pfeil = await Running(Wegfinder(new Wegsuche(null)));

        await Move(pfeil, 0, 0);
        Assert.Equal(RichtungspfeilViewModel.KeinWegText, pfeil.Hinweis);
        await Move(pfeil, 0, 30);
        Assert.Single(_searches);
        await Move(pfeil, 0, 60);

        Assert.Equal(2, _searches.Count);
    }

    [Fact]
    public async Task A_way_found_after_the_arrow_was_stopped_is_dropped()
    {
        var gate = new TaskCompletionSource();
        var pfeil = await Running(Wegfinder(gate: gate));
        _location.Move(At(0, 0), _time.GetUtcNow());

        pfeil.Stop();
        gate.SetResult();
        await pfeil.Suche;

        Assert.Null(pfeil.Weg);
    }

    [Fact]
    public async Task Fixes_while_a_search_runs_start_no_second_one()
    {
        var gate = new TaskCompletionSource();
        var pfeil = await Running(Wegfinder(gate: gate));

        _location.Move(At(0, 0), _time.GetUtcNow());
        _location.Move(At(0, 100), _time.GetUtcNow());
        gate.SetResult();
        await pfeil.Suche;

        Assert.Single(_searches);
        Assert.NotNull(pfeil.Weg);
    }
}
