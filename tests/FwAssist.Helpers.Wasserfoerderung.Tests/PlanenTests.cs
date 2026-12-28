using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core.Map;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

public sealed class PlanenTests : IDisposable
{
    private readonly Aufbau _aufbau = new();

    public void Dispose() => _aufbau.Dispose();

    // A street 2 km to the east, and a detour over a street 200 m to the north from 400 to 800 m.
    private static RoadEdge[] Strassen(bool umwegNurZuFuss = false) =>
    [
        Way(1, 1, 2, (0, 0), (400, 0)),
        Way(2, 2, 3, (400, 0), (800, 0)),
        Way(3, 3, 4, (800, 0), (2000, 0)),
        Way(4, 2, 5, (400, 0), (400, 200), driveForward: !umwegNurZuFuss, driveBackward: !umwegNurZuFuss),
        Way(5, 5, 6, (400, 200), (800, 200), driveForward: !umwegNurZuFuss, driveBackward: !umwegNurZuFuss),
        Way(6, 6, 3, (800, 200), (800, 0), driveForward: !umwegNurZuFuss, driveBackward: !umwegNurZuFuss),
    ];

    private async Task Tippe(PlanenViewModel planen, double x, double y)
    {
        planen.Karte.TippeCommand.Execute(At(x, y));

        // Compared only once nothing is calculated any more: without a UI thread the result would
        // arrive in the middle of it.
        await planen.Berechnung;
        await planen.Strecke.Pruefung;
        _aufbau.PruefeSeite();
    }

    private async Task<PlanenViewModel> Geplant(double laenge = 1600, RoadEdge[]? strassen = null, Func<double, double>? hoehe = null)
    {
        var planen = _aufbau.MitPaket(hoehe ?? (_ => 500), strassen ?? Strassen()).Oeffne().Planen;
        planen.ZeigeKarteCommand.Execute(null);
        _aufbau.PruefeSeite();
        await Tippe(planen, 0, 0);
        await Tippe(planen, laenge, 0);
        return planen;
    }

    [Fact]
    public async Task Two_taps_set_entnahme_and_abgabe_and_the_pumps_are_placed_along_the_street()
    {
        var planen = _aufbau.MitPaket(_ => 500, Strassen()).Oeffne().Planen;
        Assert.Equal("WASSERENTNAHME AUF DER KARTE SETZEN", planen.WeiterLabel);
        planen.ZeigeKarteCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(PlanenViewModel.EntnahmeText, planen.Status);

        await Tippe(planen, 0, 0);
        Assert.Equal(PlanenViewModel.AbgabeText, planen.Status);
        await Tippe(planen, 1600, 0);

        Assert.Null(planen.Status);
        Assert.True(planen.ZeigtStrecke);
        var plan = planen.Strecke.Geplant();
        Assert.InRange(plan.Laenge, 1599, 1600);
        Assert.Equal([0, 708, 1416], plan.Standorte);
        Assert.Equal(["Abgabe", "708\u00A0m", "1.416\u00A0m", "Entnahme"], planen.Karte.Marken.Select(m => m.Text));
        Assert.Equal(["2", "3", "1"], planen.Karte.Marken.Skip(1).Select(m => m.Zeichen));
        Assert.StartsWith("2\u00A0Verstärkerpumpen", planen.Strecke.PumpenText.Replace("2 V", "2\u00A0V", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_hill_brings_the_pumps_closer()
    {
        var planen = await Geplant(hoehe: x => 500 + (0.05 * x));

        Assert.InRange(planen.Strecke.Geplant().Standorte[1], 495, 505);
    }

    [Fact]
    public async Task A_wegpunkt_pulls_the_route_onto_another_street_and_can_be_taken_back()
    {
        var planen = await Geplant();
        planen.WegpunktSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(PlanenViewModel.WegpunktText, planen.Status);

        await Tippe(planen, 600, 200);

        Assert.InRange(planen.Strecke.Geplant().Laenge, 1998, 2001);
        Assert.False(planen.SetztWegpunkt);
        Assert.Single(planen.Karte.Marken, m => m.IsWegpunkt);

        planen.WegpunktSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        planen.WegpunkteLoeschenCommand.Execute(null);
        _aufbau.PruefeSeite();
        await planen.Berechnung;
        Assert.InRange(planen.Strecke.Geplant().Laenge, 1599, 1600);
    }

    [Fact]
    public async Task Wegpunkte_are_taken_in_the_order_of_the_route_however_they_were_tapped()
    {
        var planen = await Geplant();
        planen.WegpunktSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        await Tippe(planen, 1200, 0);
        planen.WegpunktSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();

        await Tippe(planen, 200, 0);

        Assert.InRange(planen.Strecke.Geplant().Laenge, 1599, 1600);
    }

    [Fact]
    public async Task A_pump_moved_back_stays_there_and_the_ones_after_follow()
    {
        var planen = await Geplant();
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.False(planen.ZeigtStrecke);
        Assert.False(planen.Strecke.VorVersetzenCommand.CanExecute(null));

        planen.Strecke.ZurueckVersetzenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.Equal([0, 688, 1396], planen.Strecke.Geplant().Standorte);
        Assert.True(planen.Strecke.VorVersetzenCommand.CanExecute(null));
        planen.Strecke.VorVersetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        planen.Strecke.VersetzenBeendenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal([0, 708, 1416], planen.Strecke.Geplant().Standorte);
    }

    [Fact]
    public async Task A_tap_on_the_route_puts_the_chosen_pump_there_but_never_beyond_the_pressure()
    {
        var planen = await Geplant();
        planen.Karte.GeheZu(At(500, 0));
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        _aufbau.PruefeSeite();

        await Tippe(planen, 500, 3);
        Assert.InRange(planen.Strecke.Geplant().Standorte[1], 499, 500);

        await Tippe(planen, 900, 0);
        Assert.Equal(708, planen.Strecke.Geplant().Standorte[1]);

        // Far off the line means neither the line nor a pump.
        await Tippe(planen, 400, 150);
        Assert.Equal(708, planen.Strecke.Geplant().Standorte[1]);
    }

    [Fact]
    public async Task The_plan_comes_back_after_the_app_was_killed_with_wegpunkt_and_moved_pump()
    {
        var planen = await Geplant();
        planen.WegpunktSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        await Tippe(planen, 600, 200);
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        _aufbau.PruefeSeite();
        planen.Strecke.ZurueckVersetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        var vorher = planen.Strecke.Geplant();

        var neu = (await _aufbau.OeffneMitStrecke()).Planen;

        Assert.Equal(vorher.Standorte, neu.Strecke.Geplant().Standorte);
        Assert.Equal(vorher.Laenge, neu.Strecke.Geplant().Laenge);
        Assert.True(neu.HasWegpunkte);
        Assert.Equal("ZUR KARTE", neu.WeiterLabel);
    }

    [Fact]
    public async Task Other_settings_place_the_pumps_anew_and_drop_a_moved_one()
    {
        var planen = await Geplant();
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        _aufbau.PruefeSeite();
        planen.Strecke.ZurueckVersetzenCommand.Execute(null);
        _aufbau.PruefeSeite();

        planen.Einstellungen.Druecke[1].IsSelected = true;

        Assert.Equal([0, 541, 1082], planen.Strecke.Geplant().Standorte.Take(3));
        Assert.Empty(planen.Strecke.Gesetzt);
    }

    [Fact]
    public async Task A_pump_no_vehicle_can_reach_is_named()
    {
        var strassen = Strassen(umwegNurZuFuss: true);
        var planen = await Geplant(strassen: strassen);
        Assert.False(planen.Strecke.HasHinweise);
        planen.WegpunktSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();

        await Tippe(planen, 600, 200);

        // At 708 m the pump stands on the footpath, 200 m north of the street.
        Assert.Contains(planen.Strecke.Hinweise, h => h.StartsWith("Pumpe 2: ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Without_a_road_graph_it_says_so_and_leads_to_the_kartenpakete()
    {
        var planen = _aufbau.MitPaket(_ => 500).Oeffne().Planen;
        await Tippe(planen, 0, 0);
        await Tippe(planen, 1000, 0);

        Assert.Equal(Streckenplaner.OhneStrassennetzText, planen.Status);
        Assert.Equal("ZU DEN KARTENPAKETEN", planen.StatusAktion);
        planen.HandleStatusCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(1, _aufbau.KartenpaketeGeoeffnet);
        Assert.Equal(["Abgabe", "Entnahme"], planen.Karte.Marken.Select(m => m.Text));
    }

    [Fact]
    public void Without_a_map_it_says_so()
    {
        var planen = _aufbau.Oeffne().Planen;

        Assert.Equal(PlanenViewModel.OhneKarteText, planen.Status);
        Assert.Equal("ZU DEN KARTENPAKETEN", planen.StatusAktion);
    }

    [Fact]
    public async Task Points_too_far_apart_are_refused()
    {
        var planen = _aufbau.MitPaket(_ => 500, Strassen()).Oeffne().Planen;
        await Tippe(planen, 0, 0);

        planen.Karte.TippeCommand.Execute(new GeoPoint(48.28, 11.05));
        await planen.Berechnung;

        Assert.Equal(Streckenplaner.ZuWeitText, planen.Status);
    }

    [Fact]
    public async Task A_pack_without_heights_calculates_level_and_says_what_is_missing()
    {
        var planen = _aufbau.MitPaket(null, Strassen()).Oeffne().Planen;
        await Tippe(planen, 0, 0);
        await Tippe(planen, 1600, 0);

        Assert.Equal(3, planen.Strecke.Geplant().Pumpen);
        Assert.Equal(PlanenViewModel.OhneHoehenText, planen.Status);
        Assert.True(planen.Strecke.HasHinweise);
    }

    [Fact]
    public async Task Deleting_leaves_nothing_on_the_phone()
    {
        var planen = await Geplant();
        planen.LoeschenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.True(planen.Strecke.HasPlan);
        Assert.Equal(PlanenViewModel.LoeschText, _aufbau.Vorleser.Said[^1]);
        Assert.DoesNotContain(PlanenViewModel.LoeschText, _aufbau.Vorleser.SaidAtOnce);

        planen.WirklichLoeschenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.False(planen.Strecke.HasPlan);
        Assert.Empty(planen.Karte.Marken);
        Assert.True(string.IsNullOrEmpty(_aufbau.Speicher.Get("wasserfoerderung.plan")));
    }

    [Fact]
    public async Task Back_goes_one_step_at_a_time()
    {
        var planen = await Geplant();
        planen.ZeigeAbschnitteCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.True(planen.GeheZurueck());
        Assert.True(planen.IsKarte);
        planen.WegpunktSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.True(planen.GeheZurueck());
        Assert.False(planen.SetztWegpunkt);
        Assert.True(planen.GeheZurueck());
        Assert.True(planen.IsEinstellungen);
        Assert.False(planen.GeheZurueck());
    }

    [Fact]
    public void Mein_standort_moves_the_map_there_and_stops_the_gps_once_it_is_accurate()
    {
        var planen = _aufbau.MitPaket(_ => 500, Strassen()).Oeffne().Planen;

        planen.Karte.ZeigeStandortCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(PlanenViewModel.StandortSuchtText, planen.Status);
        _aufbau.Fix(300, genauigkeit: 60);
        Assert.True(_aufbau.Gps.IsRunning);
        Assert.Equal(At(300, 0), planen.Karte.Map.Center);
        _aufbau.Fix(310, genauigkeit: 8);

        Assert.False(_aufbau.Gps.IsRunning);
        Assert.Single(planen.Karte.Standort);
        Assert.DoesNotContain("48.1", _aufbau.Speicher.Get("wasserfoerderung.plan") ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void Mein_standort_on_planen_does_not_end_the_recording_on_abfahren()
    {
        var seite = _aufbau.MitPaket(_ => 500, Strassen()).OeffneUndStarte();
        seite.IsPlanen = true;
        seite.Planen.Karte.ZeigeStandortCommand.Execute(null);
        _aufbau.PruefeSeite();
        _aufbau.Fix(10);

        Assert.False(seite.Planen.SuchtStandort);
        Assert.True(_aufbau.Gps.IsRunning);
        Assert.True(seite.Abfahren.Laeuft);
    }

    [Fact]
    public async Task Every_result_appears_in_the_rechenweg()
    {
        var planen = await Geplant();
        var plan = planen.Strecke.Geplant();
        var text = string.Join('\n', planen.Strecke.Rechenweg);

        Assert.Contains(Anzeige.Zahl(plan.Fuellmenge), text, StringComparison.Ordinal);
        Assert.Equal(plan.Pumpen, planen.Strecke.Abschnitte.Count);
        Assert.Equal("Druck an der Wasserabgabe:", planen.Strecke.Abschnitte[^1].DruckLabel);
    }
}
