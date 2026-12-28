using static FwAssist.Helpers.Wasserfoerderung.Tests.Beispiele;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

// The result under the map, and PUMPE VERSETZEN on it.
public sealed class VersetzenTests : IDisposable
{
    private readonly Aufbau _aufbau = new();

    public void Dispose() => _aufbau.Dispose();

    private async Task<PlanenViewModel> Geplant(double laenge, Func<double, double>? hoehe = null)
    {
        var planen = _aufbau.MitPaket(hoehe ?? (_ => 500), [Way(1, 1, 2, (0, 0), (2500, 0))]).Oeffne().Planen;
        planen.ZeigeKarteCommand.Execute(null);
        planen.Karte.TippeCommand.Execute(At(0, 0));
        planen.Karte.TippeCommand.Execute(At(laenge, 0));
        await planen.Berechnung;
        await planen.Strecke.Pruefung;
        _aufbau.PruefeSeite();
        return planen;
    }

    [Fact]
    public async Task The_result_says_length_pumps_reserve_and_filling()
    {
        var strecke = (await Geplant(1000)).Strecke;

        Assert.Matches("^(999|1\\.000)\u00A0m · ±0\u00A0m$", strecke.LaengeText);
        Assert.Equal("1\u00A0Verstärkerpumpe · 51\u00A0B-Schläuche", strecke.PumpenText);
        Assert.Equal("Dazu die Pumpe an der Entnahme. Reserve: 1\u00A0Pumpe, 4\u00A0B-Schläuche", strecke.ReserveText);
        Assert.Matches("^Füllen: mindestens 6\u00A0min · 4\\.4[0-9]{2}\u00A0l$", strecke.FuellenText);
        Assert.Collection(
            strecke.Abschnitte,
            a =>
            {
                Assert.True(a.IsEntnahme);
                Assert.Equal(("1", "Wasserentnahme bei 0\u00A0m", "Eingangsdruck an Pumpe 2:", "1,5\u00A0bar"), (a.Nummer, a.Titel, a.DruckLabel, a.Druck));
                Assert.Equal("708\u00A0m · ±0\u00A0m · 36\u00A0B-Schläuche", a.Angaben);
                Assert.Equal(("708\u00A0m", "36\u00A0B-Schläuche", "Höhe ±0\u00A0m"), (a.Schlauchweg, a.Schlaeuche, a.Hoehe));
                Assert.Equal($"Pumpe 1. {a.Titel}. {a.Angaben}. {a.DruckLabel} {a.Druck}.", a.Name);
            },
            a =>
            {
                Assert.False(a.IsEntnahme);
                Assert.Equal(("2", "Verstärkerpumpe bei 708\u00A0m", "Druck an der Wasserabgabe:"), (a.Nummer, a.Titel, a.DruckLabel));
            });
    }

    [Theory]
    [InlineData(Schlauchart.B)]
    [InlineData(Schlauchart.A)]
    [InlineData(Schlauchart.F)]
    public async Task The_hose_between_two_pumps_is_named_by_the_size_chosen(Schlauchart art)
    {
        var planen = await Geplant(1000);

        planen.Einstellungen.Schlaeuche.Single(s => s.Label == art.ToString()).IsSelected = true;
        _aufbau.PruefeSeite();

        Assert.All(planen.Strecke.Abschnitte, a => Assert.Matches($"^[0-9]+\u00A0{art}-Schl(auch|äuche)$", a.Schlaeuche));
    }

    [Fact]
    public async Task The_list_ends_with_the_wasserabgabe_and_the_schaltreihe_chosen()
    {
        var planen = await Geplant(1000);
        var strecke = planen.Strecke;
        var laenge = Anzeige.Meter(strecke.Geplant().Laenge);

        var abgabe = Assert.IsType<AbgabeZeile>(strecke.Abgabe);
        Assert.Equal(($"Wasserabgabe bei {laenge}", "An Pumpe · geschlossene Schaltreihe"), (abgabe.Titel, abgabe.Angaben));
        Assert.True(abgabe.Marke.IsAbgabe);
        Assert.Null(abgabe.NichtErreicht);

        planen.Einstellungen.Abgaben[1].IsSelected = true;
        _aufbau.PruefeSeite();

        abgabe = Assert.IsType<AbgabeZeile>(strecke.Abgabe);
        Assert.Equal(($"Wasserabgabe bei {laenge}", "In offenen Behälter · offene Schaltreihe"), (abgabe.Titel, abgabe.Angaben));
        Assert.True(abgabe.Marke.IsBehaelter);
    }

    [Fact]
    public void A_wasserabgabe_behind_a_cliff_is_said_not_to_be_reached()
    {
        // 900 m up at once: no pump gets the water there.
        var strecke = _aufbau.Oeffne().Planen.Strecke;
        strecke.Zeige(new Strecke([new(At(0, 0), 400), new(At(100, 0), 400), new(At(100.5, 0), 1300), new(At(200, 0), 1300)]), []);

        var ab = Assert.IsType<int>(strecke.Geplant().ZuSteilAb);
        Assert.Equal($"Nicht erreicht: Ab {Anzeige.Meter(ab)} ist die Strecke zu steil.", strecke.Abgabe?.NichtErreicht);
    }

    [Fact]
    public void A_recording_has_its_wasserabgabe_in_the_list_once_it_is_finished()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 300);
        Assert.Null(fahrt.Strecke.Abgabe);

        fahrt.BeendenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal($"Wasserabgabe bei {Anzeige.Meter(fahrt.Strecke.Geplant().Laenge)}", fahrt.Strecke.Abgabe?.Titel);

        fahrt.FortsetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Null(fahrt.Strecke.Abgabe);
    }

    [Fact]
    public void Without_a_route_there_is_no_result()
    {
        var strecke = _aufbau.Oeffne().Planen.Strecke;

        Assert.False(strecke.HasPlan);
        Assert.Equal([string.Empty, string.Empty, string.Empty, string.Empty, string.Empty], new[] { strecke.LaengeText, strecke.PumpenText, strecke.ReserveText, strecke.FuellenText, strecke.VersetzenText });
        Assert.Null(strecke.Ansage);
        Assert.Empty(strecke.Abschnitte);
        Assert.Null(strecke.Abgabe);
        Assert.Empty(strecke.Hinweise);
        Assert.False(strecke.VersetzenStartenCommand.CanExecute(null));
        Assert.False(strecke.NaechstePumpeCommand.CanExecute(null));
        Assert.False(strecke.ZurueckVersetzenCommand.CanExecute(null));
        Assert.False(strecke.VorVersetzenCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_route_one_pump_covers_has_none_to_move()
    {
        var strecke = (await Geplant(15)).Strecke;

        Assert.Equal("Keine Verstärkerpumpe · 1\u00A0B-Schlauch", strecke.PumpenText);
        Assert.False(strecke.VersetzenStartenCommand.CanExecute(null));
        Assert.False(strecke.NaechstePumpeCommand.CanExecute(null));
    }

    [Fact]
    public async Task Next_pump_goes_round_and_marks_the_one_it_is_at()
    {
        var planen = await Geplant(1600);
        var strecke = planen.Strecke;
        int? Gewaehlt() => planen.Karte.Marken.SingleOrDefault(m => m.IsGewaehlt) is { } m ? int.Parse(m.Zeichen, System.Globalization.CultureInfo.InvariantCulture) : null;
        Assert.Null(Gewaehlt());
        strecke.VersetzenStartenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(PlanenViewModel.VersetzenText, planen.Status);
        Assert.Equal("Pumpe 2 bei 708\u00A0m", strecke.VersetzenText);
        Assert.Equal(2, Gewaehlt());

        strecke.NaechstePumpeCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal("Pumpe 3 bei 1.416\u00A0m", strecke.VersetzenText);
        Assert.Equal(3, Gewaehlt());
        strecke.NaechstePumpeCommand.Execute(null);
        Assert.Equal(2, strecke.Versetzt);

        strecke.VersetzenBeendenCommand.Execute(null);
        Assert.Null(Gewaehlt());
        Assert.True(planen.ZeigtStrecke);
    }

    [Fact]
    public async Task The_second_pump_moves_and_the_first_stays()
    {
        var strecke = (await Geplant(1600)).Strecke;
        strecke.VersetzenStartenCommand.Execute(null);
        strecke.NaechstePumpeCommand.Execute(null);

        strecke.ZurueckVersetzenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.Equal([0, 708, 1396], strecke.Geplant().Standorte);
        Assert.Equal([708, 1396], strecke.Gesetzt);
        Assert.Equal(3, strecke.Versetzt);
    }

    [Fact]
    public async Task A_pump_cannot_go_back_past_the_one_before_it()
    {
        var strecke = (await Geplant(1000)).Strecke;
        strecke.VersetzenStartenCommand.Execute(null);

        for (var i = 0; i < 60 && strecke.ZurueckVersetzenCommand.CanExecute(null); i++)
        {
            strecke.ZurueckVersetzenCommand.Execute(null);
            strecke.TrotzdemSetzenCommand.Execute(null);
        }

        Assert.Equal(1, strecke.Geplant().Standorte[1]);
        Assert.False(strecke.ZurueckVersetzenCommand.CanExecute(null));
        Assert.True(strecke.VorVersetzenCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_tap_on_another_pump_takes_that_one_instead_of_moving_the_first()
    {
        var planen = await Geplant(1600);
        var vorher = planen.Strecke.Geplant().Standorte;
        planen.Karte.GeheZu(At(1400, 0));

        planen.Karte.TippeCommand.Execute(At(1410, 2));
        Assert.Null(planen.Strecke.Versetzt);
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        planen.Karte.TippeCommand.Execute(At(1410, 2));

        Assert.Equal(3, planen.Strecke.Versetzt);
        Assert.Equal(vorher, planen.Strecke.Geplant().Standorte);

        // On the pump already chosen, a tap means the place.
        planen.Karte.TippeCommand.Execute(At(1410, 2));
        Assert.InRange(planen.Strecke.Geplant().Standorte[2], 1409, 1410);
    }

    [Fact]
    public async Task Settings_that_need_fewer_pumps_end_the_moving_of_one_that_is_gone()
    {
        var planen = await Geplant(1000);
        planen.Strecke.VersetzenStartenCommand.Execute(null);

        planen.Einstellungen.Foerderstroeme[0].IsSelected = true;
        _aufbau.PruefeSeite();

        Assert.Equal(0, planen.Strecke.Geplant().Verstaerkerpumpen);
        Assert.False(planen.Strecke.IsVersetzen);
        Assert.Equal(string.Empty, planen.Strecke.VersetzenText);
        Assert.False(planen.Strecke.VorVersetzenCommand.CanExecute(null));
        Assert.False(planen.Strecke.ZurueckVersetzenCommand.CanExecute(null));
    }

    [Fact]
    public async Task The_map_moves_to_a_finished_route_and_not_to_one_still_growing()
    {
        var planen = await Geplant(1000);
        Assert.Equal(planen.Karte.Linie, planen.Karte.Ausschnitt);
        Assert.Equal(At(0, 0), planen.Karte.Linie[0]);

        planen.WirklichLoeschenCommand.Execute(null);
        Assert.Empty(planen.Karte.Linie);
        Assert.Empty(planen.Karte.Ausschnitt);

        var fahrt = _aufbau.OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 100);
        Assert.NotEmpty(fahrt.Karte.Linie);
        Assert.Empty(fahrt.Karte.Ausschnitt);
        Assert.DoesNotContain(fahrt.Karte.Marken, m => m.IsAbgabe);
        fahrt.BeendenCommand.Execute(null);
        Assert.Equal(fahrt.Karte.Linie, fahrt.Karte.Ausschnitt);
        Assert.Single(fahrt.Karte.Marken, m => m.IsAbgabe);
    }

    [Fact]
    public async Task Keeping_the_plan_closes_the_question_and_back_does_too()
    {
        var planen = await Geplant(1000);
        planen.LoeschenCommand.Execute(null);
        planen.BehaltenCommand.Execute(null);
        Assert.False(planen.FragtLoeschen);
        Assert.Equal(PlanenViewModel.LoeschText, _aufbau.Vorleser.Withdrawn[^1]);
        planen.LoeschenCommand.Execute(null);
        Assert.True(planen.GeheZurueck());
        Assert.False(planen.FragtLoeschen);
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        Assert.True(planen.GeheZurueck());
        Assert.False(planen.Strecke.IsVersetzen);
        Assert.True(planen.IsKarte);

        planen.LoeschenCommand.Execute(null);
        planen.WirklichLoeschenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.False(planen.FragtLoeschen);
        Assert.False(planen.HasPunkte);
        Assert.True(planen.ZeigtSetzen);
        Assert.Equal(PlanenViewModel.EntnahmeText, planen.Status);
    }

    [Fact]
    public async Task Going_to_the_settings_ends_what_was_being_set()
    {
        var planen = await Geplant(1000);
        planen.WegpunktSetzenCommand.Execute(null);
        planen.WegpunktAbbrechenCommand.Execute(null);
        Assert.False(planen.SetztWegpunkt);
        planen.WegpunktSetzenCommand.Execute(null);
        Assert.False(planen.ZeigtStrecke);
        Assert.False(planen.ZeigtSetzen);

        planen.ZeigeEinstellungenCommand.Execute(null);
        Assert.False(planen.SetztWegpunkt);
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        planen.ZeigeEinstellungenCommand.Execute(null);

        Assert.False(planen.Strecke.IsVersetzen);
        Assert.True(planen.IsEinstellungen);
        _aufbau.PruefeSeite();
    }

    [Fact]
    public async Task While_the_ways_are_read_it_says_so_and_a_deleted_plan_does_not_come_back()
    {
        var planen = _aufbau.MitPaket(_ => 500, [Way(1, 1, 2, (0, 0), (2500, 0))]).Oeffne().Planen;
        var tor = new TaskCompletionSource();
        _aufbau.Pakete.RoadsReadGate = tor;
        planen.Karte.TippeCommand.Execute(At(0, 0));
        planen.Karte.TippeCommand.Execute(At(1000, 0));
        Assert.True(planen.IsRechnet);
        Assert.Equal(PlanenViewModel.RechnetText, planen.Status);
        _aufbau.PruefeSeite();
        var alte = planen.Berechnung;

        planen.WirklichLoeschenCommand.Execute(null);
        Assert.False(planen.IsRechnet);
        tor.SetResult();
        await alte;

        Assert.False(planen.Strecke.HasPlan);
        Assert.Empty(planen.Karte.Marken);
    }

    [Fact]
    public async Task Points_with_no_way_between_them_or_outside_every_pack_say_so()
    {
        var planen = await Geplant(1000);
        planen.WirklichLoeschenCommand.Execute(null);
        planen.Karte.TippeCommand.Execute(At(0, 3000));
        planen.Karte.TippeCommand.Execute(At(500, 3000));
        await planen.Berechnung;
        Assert.Equal(Streckenplaner.KeinWegText, planen.Status);
        Assert.Null(planen.StatusAktion);
        Assert.Equal(["1", string.Empty], planen.Karte.Marken.Select(m => m.Zeichen).OrderDescending());

        planen.WirklichLoeschenCommand.Execute(null);
        planen.Karte.TippeCommand.Execute(At(0, 0));
        planen.Karte.TippeCommand.Execute(new(49.5, 11.25));
        await planen.Berechnung;
        Assert.Equal(Streckenplaner.OhnePaketText, planen.Status);
        Assert.Equal("ZU DEN KARTENPAKETEN", planen.StatusAktion);
    }

    [Theory]
    [InlineData("quatsch")]
    [InlineData("48.17,11.25|48.17,11.26|")]
    [InlineData("48.17|48.17,11.26||")]
    [InlineData("48.17,NaN|48.17,11.26||")]
    public void A_damaged_plan_opens_as_none(string gespeichert)
    {
        _aufbau.Speicher.Set("wasserfoerderung.plan", gespeichert);

        Assert.False(_aufbau.MitPaket(_ => 500).Oeffne().Planen.HasPunkte);
    }

    [Fact]
    public void The_entnahme_alone_is_kept_too()
    {
        var planen = _aufbau.MitPaket(_ => 500).Oeffne().Planen;
        planen.Karte.TippeCommand.Execute(At(300, 0));

        var neu = _aufbau.Oeffne().Planen;

        Assert.Equal(PlanenViewModel.AbgabeText, neu.Status);
        Assert.Equal(At(300, 0).Longitude, neu.Karte.Map.Center.Longitude, precision: 5);
        Assert.Equal("Entnahme", Assert.Single(neu.Karte.Marken).Text);
    }

    [Fact]
    public void Figures_are_written_as_the_crew_says_them()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch(Formular), [350, 600, 920, 1120]);
        Assert.Equal(2, plan.Reservepumpen);
        Assert.Equal("1\u00A0B-Schlauch", Anzeige.Schlaeuche(1, Auftrag()));
        Assert.Equal("1\u00A0B-Schlauch", Anzeige.SchlaeucheJeLeitung(1, Auftrag()));
        Assert.Equal("2\u00A0×\u00A025\u00A0B-Schläuche", Anzeige.SchlaeucheJeLeitung(50, Auftrag() with { Leitungen = 2 }));
        Assert.Equal("−4,5\u00A0m", Anzeige.Hoehe(-4.5m));
        Assert.Equal("−0,1\u00A0bar", Anzeige.Bar(-0.05m));
        Assert.Equal("1,2346", Anzeige.Zahl(1.23456m));
    }
}
