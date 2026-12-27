using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.AppLogic.Tests;
using FwAssist.Core.Map;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

/// <summary>A Wegpunkt that was set can be moved and deleted on its own (#317).</summary>
public sealed class WegpunktTests : IDisposable
{
    private readonly Aufbau _aufbau = new();

    public void Dispose() => _aufbau.Dispose();

    // A street 2 km to the east, with a detour of 400 m over a street 200 m to the north from 400 to
    // 800 m, another one from 1000 to 1400 m, and a street of its own that leads nowhere.
    private static RoadEdge[] Strassen =>
    [
        Way(1, 1, 2, (0, 0), (400, 0)),
        Way(2, 2, 3, (400, 0), (800, 0)),
        Way(3, 3, 4, (800, 0), (1000, 0)),
        Way(4, 4, 5, (1000, 0), (1400, 0)),
        Way(5, 5, 6, (1400, 0), (2000, 0)),
        Way(6, 2, 7, (400, 0), (400, 200)),
        Way(7, 7, 8, (400, 200), (800, 200)),
        Way(8, 8, 3, (800, 200), (800, 0)),
        Way(9, 4, 9, (1000, 0), (1000, 200)),
        Way(10, 9, 10, (1000, 200), (1400, 200)),
        Way(11, 10, 5, (1400, 200), (1400, 0)),
        Way(12, 11, 12, (600, 800), (900, 800)),
    ];

    // The page is only compared once nothing is calculated any more: without a UI thread the result
    // would arrive in the middle of it.
    private async Task Fertig(PlanenViewModel planen)
    {
        await planen.Berechnung;
        await planen.Strecke.Pruefung;
        _aufbau.PruefeSeite();
    }

    private Task Tippe(PlanenViewModel planen, double x, double y)
    {
        planen.Karte.TippeCommand.Execute(At(x, y));
        return Fertig(planen);
    }

    private async Task<PlanenViewModel> Geplant(params (double X, double Y)[] wegpunkte)
    {
        var planen = _aufbau.MitPaket(_ => 500, Strassen).Oeffne().Planen;
        planen.ZeigeKarteCommand.Execute(null);
        planen.Karte.GeheZu(At(600, 0));
        await Tippe(planen, 0, 0);
        await Tippe(planen, 1600, 0);
        foreach (var (x, y) in wegpunkte)
        {
            planen.WegpunktSetzenCommand.Execute(null);
            await Tippe(planen, x, y);
        }

        return planen;
    }

    // In the order along the hose; on the map the chosen one is drawn last, over the others.
    private static List<GeoPoint> Wegpunkte(PlanenViewModel planen)
    {
        List<GeoPoint> wegpunkte = [.. planen.Karte.Marken.Where(m => m.IsWegpunkt && !m.IsGewaehlt).Select(m => m.Position)];
        if (planen.GewaehlterWegpunkt is { } stelle)
        {
            wegpunkte.Insert(stelle, Gewaehlt(planen).Position);
        }

        return wegpunkte;
    }

    private static Kartenmarke Gewaehlt(PlanenViewModel planen) => Assert.Single(planen.Karte.Marken, m => m.IsGewaehlt);

    [Fact]
    public async Task A_tap_on_a_wegpunkt_chooses_it_and_one_elsewhere_moves_only_that_one()
    {
        var planen = await Geplant((600, 200), (1200, 200));
        Assert.InRange(planen.Strecke.Geplant().Laenge, 2397, 2401);

        await Tippe(planen, 1205, 195);
        Assert.Equal(1, planen.GewaehlterWegpunkt);
        Assert.Equal("Wegpunkt 2", Gewaehlt(planen).Text);
        Assert.Same(Gewaehlt(planen), planen.Karte.Marken[^1]);
        Assert.False(planen.ZeigtStrecke);
        Assert.False(planen.ZeigtSetzen);
        Assert.False(planen.ZeigtWegpunktAendern);
        Assert.Equal("Wegpunkt 2 versetzen: tippe auf die Karte.", planen.Status);

        await Tippe(planen, 1200, 0);

        Assert.Equal([At(600, 200), At(1200, 0)], Wegpunkte(planen));
        Assert.InRange(planen.Strecke.Geplant().Laenge, 1998, 2001);
        Assert.Equal(At(1200, 0), Gewaehlt(planen).Position);
        planen.WegpunktFertigCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.True(planen.ZeigtStrecke);
        Assert.True(planen.ZeigtWegpunktAendern);
        Assert.DoesNotContain(planen.Karte.Marken, m => m.IsGewaehlt);
    }

    [Fact]
    public async Task A_tap_beside_every_wegpunkt_does_nothing_while_none_is_chosen()
    {
        var planen = await Geplant((600, 200));
        var berechnung = planen.Berechnung;

        await Tippe(planen, 600, 100);

        Assert.False(planen.IsWegpunktGewaehlt);
        Assert.Same(berechnung, planen.Berechnung);
    }

    [Fact]
    public async Task A_wegpunkt_is_chosen_within_a_fingertip_of_its_mark()
    {
        var planen = await Geplant((600, 200));
        var meter = planen.Karte.Meter(1, At(600, 200));

        await Tippe(planen, 600 + (36 * meter), 200);
        Assert.False(planen.IsWegpunktGewaehlt);

        await Tippe(planen, 600 + (28 * meter), 200);
        Assert.True(planen.IsWegpunktGewaehlt);
        Assert.Equal([At(600, 200)], Wegpunkte(planen));
    }

    [Fact]
    public async Task The_mark_moves_at_once_while_the_route_is_still_being_found()
    {
        var planen = await Geplant((600, 200));
        await Tippe(planen, 600, 200);
        var tor = new TaskCompletionSource();
        _aufbau.Pakete.RoadsReadGate = tor;

        planen.Karte.TippeCommand.Execute(At(1200, 200));

        Assert.True(planen.IsRechnet);
        Assert.Equal(At(1200, 200), Gewaehlt(planen).Position);
        tor.SetResult();
        await Fertig(planen);
        Assert.Equal([At(1200, 200)], Wegpunkte(planen));
    }

    [Fact]
    public async Task A_tap_on_the_mark_of_the_chosen_wegpunkt_leaves_it_and_one_just_beside_it_moves_it()
    {
        var planen = await Geplant((600, 200));
        var meter = planen.Karte.Meter(1, At(600, 200));
        await Tippe(planen, 600, 200);

        await Tippe(planen, 600 + (20 * meter), 200);
        Assert.Equal([At(600, 200)], Wegpunkte(planen));

        await Tippe(planen, 600 + (25 * meter), 200);
        Assert.Equal([At(600 + (25 * meter), 200)], Wegpunkte(planen));
        Assert.Equal(0, planen.GewaehlterWegpunkt);
    }

    [Fact]
    public async Task A_wegpunkt_moved_past_another_one_changes_places_with_it()
    {
        var planen = await Geplant((600, 200), (900, 0));
        await Tippe(planen, 600, 200);

        await Tippe(planen, 1300, 0);

        Assert.Equal([At(900, 0), At(1300, 0)], Wegpunkte(planen));
        Assert.Equal(1, planen.GewaehlterWegpunkt);
        Assert.InRange(planen.Strecke.Geplant().Laenge, 1599, 1600);
    }

    [Fact]
    public async Task One_of_several_wegpunkte_is_deleted_and_the_others_stay()
    {
        var planen = await Geplant((600, 200), (1200, 200));
        await Tippe(planen, 600, 200);

        planen.WegpunktLoeschenCommand.Execute(null);
        await Fertig(planen);

        Assert.False(planen.IsWegpunktGewaehlt);
        Assert.Equal([At(1200, 200)], Wegpunkte(planen));
        Assert.InRange(planen.Strecke.Geplant().Laenge, 1998, 2001);

        // Nothing is chosen any more, so nothing more goes.
        planen.WegpunktLoeschenCommand.Execute(null);
        await Fertig(planen);
        Assert.Single(Wegpunkte(planen));
    }

    [Fact]
    public async Task The_buttons_step_through_the_wegpunkte_and_bring_each_onto_the_map()
    {
        var planen = await Geplant((600, 200), (1200, 200));
        planen.WegpunktAendernCommand.Execute(null);
        _aufbau.PruefeSeite();
        var zoom = planen.Karte.Map.Zoom;
        Assert.Equal(0, planen.GewaehlterWegpunkt);
        Assert.Equal(At(600, 200), planen.Karte.Map.Center);

        planen.NaechsterWegpunktCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(1, planen.GewaehlterWegpunkt);
        Assert.Equal(At(1200, 200), planen.Karte.Map.Center);
        Assert.Equal(zoom, planen.Karte.Map.Zoom);

        planen.NaechsterWegpunktCommand.Execute(null);
        Assert.Equal(0, planen.GewaehlterWegpunkt);
        Assert.Equal(
            ["Wegpunkt 1 versetzen: tippe auf die Karte.", "Wegpunkt 2 versetzen: tippe auf die Karte.", "Wegpunkt 1 versetzen: tippe auf die Karte."],
            _aufbau.Vorleser.Said.TakeLast(3));
    }

    [Fact]
    public async Task There_is_no_next_wegpunkt_with_one_and_none_to_change_without()
    {
        var planen = await Geplant();
        Assert.False(planen.ZeigtWegpunktAendern);
        planen.WegpunktAendernCommand.Execute(null);
        Assert.False(planen.IsWegpunktGewaehlt);

        planen.WegpunktSetzenCommand.Execute(null);
        await Tippe(planen, 600, 200);
        Assert.True(planen.ZeigtWegpunktAendern);
        Assert.False(planen.NaechsterWegpunktCommand.CanExecute(null));

        planen.WegpunktSetzenCommand.Execute(null);
        Assert.False(planen.ZeigtWegpunktAendern);
        await Tippe(planen, 1200, 200);
        Assert.True(planen.NaechsterWegpunktCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Without_a_route_a_badly_placed_wegpunkt_is_moved_or_deleted(bool versetzen)
    {
        var planen = await Geplant((1200, 200), (700, 800));
        Assert.False(planen.Strecke.HasPlan);
        Assert.True(planen.ZeigtSetzen);
        Assert.True(planen.ZeigtWegpunktAendern);
        var fehler = Assert.IsType<string>(planen.Status);

        await Tippe(planen, 700, 800);
        Assert.StartsWith(fehler, planen.Status, StringComparison.Ordinal);
        Assert.EndsWith(" versetzen: tippe auf die Karte.", planen.Status, StringComparison.Ordinal);
        Assert.False(planen.ZeigtSetzen);
        Assert.Equal(["Abgabe", "Entnahme"], planen.Karte.Marken.Where(m => !m.IsWegpunkt).Select(m => m.Text));

        if (versetzen)
        {
            await Tippe(planen, 600, 200);
            Assert.Equal([At(600, 200), At(1200, 200)], Wegpunkte(planen));
            Assert.InRange(planen.Strecke.Geplant().Laenge, 2397, 2401);
        }
        else
        {
            planen.WegpunktLoeschenCommand.Execute(null);
            await Fertig(planen);
            Assert.Equal([At(1200, 200)], Wegpunkte(planen));
            Assert.InRange(planen.Strecke.Geplant().Laenge, 1998, 2001);
        }

        Assert.Null(planen.Fehler);
    }

    [Fact]
    public async Task Without_a_route_a_wegpunkt_moved_past_another_one_still_takes_its_place()
    {
        var planen = await Geplant((600, 200), (700, 800));
        Assert.False(planen.Strecke.HasPlan);
        planen.WegpunktAendernCommand.Execute(null);
        while (Gewaehlt(planen).Position != At(700, 800))
        {
            planen.NaechsterWegpunktCommand.Execute(null);
        }

        await Tippe(planen, 200, 0);

        Assert.Equal([At(200, 0), At(600, 200)], Wegpunkte(planen));
        Assert.InRange(planen.Strecke.Geplant().Laenge, 1998, 2001);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Fertig_and_back_end_the_choice_and_leave_the_plan(bool back)
    {
        var planen = await Geplant((600, 200));
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        planen.Strecke.ZurueckVersetzenCommand.Execute(null);
        planen.Strecke.VersetzenBeendenCommand.Execute(null);
        var plan = planen.Strecke.Geplant();
        await Tippe(planen, 600, 200);

        if (back)
        {
            Assert.True(planen.GeheZurueck());
        }
        else
        {
            planen.WegpunktFertigCommand.Execute(null);
        }

        _aufbau.PruefeSeite();
        Assert.False(planen.IsWegpunktGewaehlt);
        Assert.True(planen.IsKarte);
        Assert.Same(plan, planen.Strecke.Geplant());
        Assert.Null(planen.Status);
    }

    [Fact]
    public async Task A_moved_and_a_deleted_wegpunkt_survive_the_app_being_killed()
    {
        var planen = await Geplant((600, 200), (1200, 200));
        await Tippe(planen, 600, 200);
        planen.WegpunktLoeschenCommand.Execute(null);
        await Fertig(planen);
        await Tippe(planen, 1200, 200);
        await Tippe(planen, 1100, 200);

        var neu = _aufbau.Oeffne().Planen;
        await neu.Berechnung;

        var wegpunkt = Assert.Single(Wegpunkte(neu));
        Assert.InRange(GeoMath.Metres(At(1100, 200), wegpunkt), 0, 1);
        Assert.False(neu.IsWegpunktGewaehlt);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_app_killed_while_the_route_is_being_found_keeps_the_change_without_the_old_pumps(bool versetzen)
    {
        var planen = await Geplant((600, 200));
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        planen.Strecke.ZurueckVersetzenCommand.Execute(null);
        planen.Strecke.VersetzenBeendenCommand.Execute(null);
        await Tippe(planen, 600, 200);
        var tor = new TaskCompletionSource();
        _aufbau.Pakete.RoadsReadGate = tor;
        if (versetzen)
        {
            planen.Karte.TippeCommand.Execute(At(1200, 200));
        }
        else
        {
            planen.WegpunktLoeschenCommand.Execute(null);
        }

        Assert.True(planen.IsRechnet);
        var plan = _aufbau.Speicher.Get("wasserfoerderung.plan");
        tor.SetResult();
        await Fertig(planen);

        Assert.Equal(_aufbau.Speicher.Get("wasserfoerderung.plan"), plan);
        Assert.Empty(planen.Strecke.Gesetzt);
    }

    // Another pack is removed; the route does not need it.
    private void AenderePakete() =>
        _aufbau.Pakete.Remove(new InstalledRegionPack(FakeRegionPackLibrary.Pack("anderswo", "Anderswo"), "anderswo"));

    private static void VersetzePumpe(PlanenViewModel planen)
    {
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        planen.Strecke.ZurueckVersetzenCommand.Execute(null);
        planen.Strecke.VersetzenBeendenCommand.Execute(null);
        Assert.NotEmpty(planen.Strecke.Gesetzt);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_pack_changed_while_the_route_is_being_found_does_not_bring_the_old_pumps_back(bool versetzen)
    {
        var planen = await Geplant((600, 200));
        VersetzePumpe(planen);
        await Tippe(planen, 600, 200);
        var tor = new TaskCompletionSource();
        _aufbau.Pakete.RoadsReadGate = tor;
        if (versetzen)
        {
            planen.Karte.TippeCommand.Execute(At(1200, 200));
        }
        else
        {
            planen.WegpunktLoeschenCommand.Execute(null);
        }

        var plan = _aufbau.Speicher.Get("wasserfoerderung.plan");
        AenderePakete();

        Assert.True(planen.IsRechnet);
        Assert.Equal(plan, _aufbau.Speicher.Get("wasserfoerderung.plan"));
        tor.SetResult();
        await Fertig(planen);
        Assert.Empty(planen.Strecke.Gesetzt);

        // A pump moved after that is the user's again, and a pack leaves it alone.
        planen.WegpunktFertigCommand.Execute(null);
        VersetzePumpe(planen);
        var gesetzt = planen.Strecke.Gesetzt.ToList();
        AenderePakete();
        await Fertig(planen);
        Assert.Equal(gesetzt, planen.Strecke.Gesetzt);
    }

    [Fact]
    public async Task A_pack_changed_while_the_kept_plan_is_being_opened_leaves_its_pumps()
    {
        var planen = await Geplant((600, 200));
        VersetzePumpe(planen);
        var gesetzt = planen.Strecke.Gesetzt.ToList();
        var tor = new TaskCompletionSource();
        _aufbau.Pakete.RoadsReadGate = tor;
        var neu = _aufbau.Oeffne().Planen;

        AenderePakete();

        tor.SetResult();
        await planen.Berechnung;
        await Fertig(neu);
        Assert.Equal(gesetzt, neu.Strecke.Gesetzt);
    }

    [Fact]
    public async Task Settings_changed_while_a_pack_restarts_the_routing_still_reset_the_pumps()
    {
        var planen = await Geplant((600, 200));
        VersetzePumpe(planen);
        var tor = new TaskCompletionSource();
        _aufbau.Pakete.RoadsReadGate = tor;
        AenderePakete();

        planen.Einstellungen.Foerderstroeme[0].IsSelected = true;
        AenderePakete();

        Assert.True(planen.IsRechnet);
        Assert.EndsWith("|", _aufbau.Speicher.Get("wasserfoerderung.plan"), StringComparison.Ordinal);
        tor.SetResult();
        await Fertig(planen);
        Assert.Empty(planen.Strecke.Gesetzt);
    }

    [Fact]
    public async Task Settings_changed_while_the_kept_plan_is_being_opened_reset_its_pumps()
    {
        var planen = await Geplant((600, 200));
        VersetzePumpe(planen);
        var tor = new TaskCompletionSource();
        _aufbau.Pakete.RoadsReadGate = tor;
        var neu = _aufbau.Oeffne().Planen;

        neu.Einstellungen.Foerderstroeme[0].IsSelected = true;

        Assert.EndsWith("|", _aufbau.Speicher.Get("wasserfoerderung.plan"), StringComparison.Ordinal);
        tor.SetResult();
        await Fertig(neu);
        Assert.Empty(neu.Strecke.Gesetzt);
    }

    [Fact]
    public async Task While_a_changed_route_is_being_found_the_old_one_is_not_offered()
    {
        var planen = await Geplant((600, 200), (1200, 200));
        Assert.True(planen.ZeigtStrecke);
        var tor = new TaskCompletionSource();
        _aufbau.Pakete.RoadsReadGate = tor;
        planen.WegpunktAendernCommand.Execute(null);

        planen.WegpunktLoeschenCommand.Execute(null);

        _aufbau.PruefeSeite();
        Assert.True(planen.Strecke.HasPlan);
        Assert.False(planen.ZeigtStrecke);
        Assert.False(planen.ZeigtSetzen);
        Assert.False(planen.ZeigtWegpunktAendern);
        Assert.Equal(PlanenViewModel.RechnetText, planen.Status);
        tor.SetResult();
        await Fertig(planen);
        Assert.True(planen.ZeigtStrecke);
        Assert.True(planen.ZeigtWegpunktAendern);
        Assert.Null(planen.Status);
    }

    [Fact]
    public async Task A_pack_changed_while_a_pump_is_moved_ends_the_moving_and_keeps_the_pump()
    {
        var planen = await Geplant((600, 200));
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        planen.Strecke.ZurueckVersetzenCommand.Execute(null);
        var gesetzt = planen.Strecke.Gesetzt.ToList();
        Assert.NotEmpty(gesetzt);
        var tor = new TaskCompletionSource();
        _aufbau.Pakete.RoadsReadGate = tor;

        AenderePakete();

        _aufbau.PruefeSeite();
        Assert.False(planen.Strecke.IsVersetzen);
        Assert.Equal(PlanenViewModel.RechnetText, planen.Status);
        tor.SetResult();
        await Fertig(planen);
        Assert.Equal(gesetzt, planen.Strecke.Gesetzt);
    }

    [Fact]
    public async Task The_way_to_the_kartenpakete_stays_while_a_wegpunkt_is_chosen()
    {
        var planen = await Geplant();
        planen.WegpunktSetzenCommand.Execute(null);
        planen.Karte.TippeCommand.Execute(new GeoPoint(49.5, 11.25));
        await Fertig(planen);
        Assert.Equal(Streckenplaner.OhnePaketText, planen.Status);

        planen.WegpunktAendernCommand.Execute(null);

        _aufbau.PruefeSeite();
        Assert.Equal("ZU DEN KARTENPAKETEN", planen.StatusAktion);
    }

    [Fact]
    public async Task While_a_pump_is_moved_a_tap_on_a_wegpunkt_means_the_route()
    {
        var planen = await Geplant((600, 0));
        planen.Strecke.VersetzenStartenCommand.Execute(null);

        await Tippe(planen, 600, 0);

        Assert.False(planen.IsWegpunktGewaehlt);
        Assert.InRange(planen.Strecke.Geplant().Standorte[1], 599, 601);
    }

    [Fact]
    public async Task Leaving_the_map_and_deleting_all_wegpunkte_or_the_plan_end_the_choice()
    {
        var planen = await Geplant((600, 200));
        planen.WegpunktAendernCommand.Execute(null);
        planen.ZeigeEinstellungenCommand.Execute(null);
        Assert.False(planen.IsWegpunktGewaehlt);

        planen.WegpunktAendernCommand.Execute(null);
        planen.WegpunkteLoeschenCommand.Execute(null);
        await Fertig(planen);
        Assert.False(planen.IsWegpunktGewaehlt);

        planen.WegpunktSetzenCommand.Execute(null);
        await Tippe(planen, 600, 200);
        planen.WegpunktAendernCommand.Execute(null);
        planen.WirklichLoeschenCommand.Execute(null);
        await Fertig(planen);
        Assert.False(planen.IsWegpunktGewaehlt);
        Assert.Empty(planen.Karte.Marken);
    }
}
