using FwAssist.AppLogic.Services.Location;
using FwAssist.AppLogic.Services.Map;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

// What the recording says and keeps along the way; AbfahrenTests has where the pumps go.
public sealed class AufzeichnungTests : IDisposable
{
    private readonly Aufbau _aufbau = new();

    public void Dispose() => _aufbau.Dispose();

    [Fact]
    public void Before_the_start_it_offers_to_record_and_afterwards_leads_to_the_recording()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).Oeffne().Abfahren;
        Assert.Equal("AUFZEICHNUNG STARTEN", fahrt.StartLabel);
        Assert.Null(fahrt.Status);
        Assert.Equal("8,5\u00A0bar", fahrt.RestText);
        Assert.Equal(string.Empty, fahrt.SeitPumpeText);
        Assert.Equal(string.Empty, fahrt.GesamtText);
        Assert.Equal(0, fahrt.Verbraucht, precision: 3);

        fahrt.StartenCommand.Execute(null);
        _aufbau.Fix(0);
        fahrt.ZeigeEinstellungenCommand.Execute(null);

        Assert.Equal("ZUR AUFZEICHNUNG", fahrt.StartLabel);
        fahrt.StartenCommand.Execute(null);
        Assert.True(fahrt.IsKarte);
        Assert.Equal(1, _aufbau.Gps.Starts);
    }

    [Fact]
    public void The_start_waits_for_an_accurate_position_and_says_how_accurate_it_is()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).Oeffne().Abfahren;
        fahrt.StartenCommand.Execute(null);
        Assert.True(fahrt.IsKarte);
        Assert.Equal("Suche Standort der Wasserentnahme …", fahrt.Status);

        _aufbau.Fix(50, genauigkeit: 15.2);
        Assert.Equal("GPS auf ± 16 m genau. Für den Start sind 15 m nötig. Im Freien warten.", fahrt.Status);
        Assert.Equal(At(50, 0), fahrt.Karte.Map.Center);
        _aufbau.Fix(50, genauigkeit: 5, isEarlier: true);
        Assert.False(fahrt.Laeuft);

        _aufbau.Fix(60, genauigkeit: 15);
        Assert.True(fahrt.Laeuft);
        Assert.False(fahrt.Sucht);
        Assert.Equal(At(60, 0), Assert.Single(fahrt.Strecke.Gelegt().Punkte).Position);
    }

    [Fact]
    public void Giving_up_the_search_turns_everything_off_again()
    {
        _aufbau.Barometer.Exists = true;
        var fahrt = _aufbau.Oeffne().Abfahren;
        fahrt.StartenCommand.Execute(null);
        Assert.True(_aufbau.Barometer.IsRunning);

        Assert.True(fahrt.GeheZurueck());

        Assert.False(fahrt.Sucht);
        Assert.True(fahrt.IsEinstellungen);
        Assert.False(_aufbau.Gps.IsRunning);
        Assert.False(_aufbau.Barometer.IsRunning);
        _aufbau.Fix(0);
        Assert.False(fahrt.HasFahrt);
        Assert.Null(fahrt.Karte.Fix);
        Assert.False(fahrt.GeheZurueck());
    }

    [Fact]
    public async Task Giving_up_while_android_asks_records_nothing_and_leaves_the_gps_off()
    {
        var tor = new TaskCompletionSource();
        _aufbau.Gps.PermissionGate = tor;
        var fahrt = _aufbau.Oeffne().Abfahren;
        var start = fahrt.StartenCommand.ExecuteAsync(null);
        fahrt.AbbrechenCommand.Execute(null);

        tor.SetResult();
        await start;

        Assert.True(fahrt.IsEinstellungen);
        Assert.False(_aufbau.Gps.IsRunning);
    }

    [Fact]
    public void Leaving_the_helper_ends_the_search_for_the_start()
    {
        var seite = _aufbau.MitPaket(_ => 500).Oeffne();
        seite.Abfahren.StartenCommand.Execute(null);

        seite.Leave();

        Assert.False(seite.Abfahren.Sucht);
        Assert.False(_aufbau.Gps.IsRunning);
        _aufbau.Fix(0);
        Assert.False(seite.Abfahren.HasFahrt);
        seite.Enter();
        Assert.False(_aufbau.Gps.IsRunning);
    }

    [Fact]
    public void The_second_back_leaves_only_within_five_seconds()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        Assert.True(fahrt.GeheZurueck());
        _aufbau.PruefeSeite();
        Assert.Equal(AbfahrenViewModel.ZurueckText, fahrt.Status);

        _aufbau.Fahre(0, 40);
        Assert.Equal(AbfahrenViewModel.ZurueckText, fahrt.Status);
        _aufbau.Fahre(40, 50);
        Assert.Null(fahrt.Status);

        Assert.True(fahrt.GeheZurueck());
        _aufbau.Uhr.Advance(TimeSpan.FromSeconds(5));
        Assert.True(fahrt.GeheZurueck());
        _aufbau.Uhr.Advance(TimeSpan.FromSeconds(4));
        Assert.False(fahrt.GeheZurueck());
        Assert.True(fahrt.Laeuft);
    }

    [Fact]
    public void Back_closes_what_is_open_one_at_a_time_and_ends_on_the_settings()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 800);
        fahrt.BeendenCommand.Execute(null);
        fahrt.Strecke.VersetzenStartenCommand.Execute(null);
        fahrt.ZeigeAbschnitteCommand.Execute(null);
        fahrt.LoeschenCommand.Execute(null);
        fahrt.Karte.QuellenZeigenCommand.Execute(null);

        Assert.True(fahrt.GeheZurueck());
        Assert.False(fahrt.Karte.ZeigtQuellen);
        Assert.True(fahrt.FragtLoeschen);
        Assert.True(fahrt.GeheZurueck());
        Assert.False(fahrt.FragtLoeschen);
        Assert.True(fahrt.IsAbschnitte);
        Assert.True(fahrt.GeheZurueck());
        Assert.True(fahrt.IsKarte);
        Assert.Equal(PlanenViewModel.VersetzenText, fahrt.Status);
        Assert.True(fahrt.GeheZurueck());
        Assert.False(fahrt.Strecke.IsVersetzen);
        Assert.True(fahrt.ZeigtStrecke);
        Assert.True(fahrt.GeheZurueck());
        Assert.True(fahrt.IsEinstellungen);
        Assert.False(fahrt.GeheZurueck());
        _aufbau.PruefeSeite();
    }

    [Fact]
    public void The_drive_counts_from_the_last_pump_and_in_total()
    {
        var fahrt = _aufbau.MitPaket(x => 500 + (0.05 * x)).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 200);
        Assert.Matches("^Seit der Entnahme: (199|200)\u00A0m · \\+(9,9|10)\u00A0m$", fahrt.SeitPumpeText);
        Assert.Matches("^Gesamt: (199|200)\u00A0m · Keine Verstärkerpumpe$", fahrt.GesamtText);
        Assert.InRange(fahrt.Verbraucht, 0.38, 0.41);

        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        _aufbau.Fahre(200, 300);

        Assert.Matches("^Seit Pumpe 2: (9[0-9]|100)\u00A0m · \\+(4,[5-9]|5)\u00A0m$", fahrt.SeitPumpeText);
        Assert.Matches("^Gesamt: (29[0-9]|300)\u00A0m · 1\u00A0Verstärkerpumpe$", fahrt.GesamtText);
    }

    [Fact]
    public void Downhill_it_says_what_was_gained()
    {
        var fahrt = _aufbau.MitPaket(x => 500 - (0.2 * x)).OeffneUndStarte().Abfahren;

        _aufbau.Fahre(0, 200);

        // 4 bar gained, 2.4 lost to friction.
        Assert.Matches("^Bergab 1,[56]\u00A0bar gewonnen$", fahrt.VerbrauchtText);
        Assert.Equal(0, fahrt.Verbraucht, precision: 3);
    }

    [Fact]
    public void The_alarm_describes_the_section_that_ends_at_its_pump()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        Assert.Equal(string.Empty, fahrt.AlarmAbschnitt);
        Assert.Equal(string.Empty, fahrt.AlarmDruck);
        Assert.Equal(string.Empty, fahrt.AlarmText);
        Assert.Equal(string.Empty, fahrt.AlarmTitel);

        var bei = _aufbau.Fahre(0, 2000, () => fahrt.IsAlarm);
        _aufbau.Fahre(bei, bei + 50);

        Assert.False(fahrt.ZeigtFahrt);
        Assert.Matches("^bei 70[0-9]\u00A0m, [4-6][0-9]\u00A0m hinter dir$", fahrt.AlarmText);
        Assert.Matches("^Abschnitt 1: 70[0-9]\u00A0m · ±0\u00A0m · 36\u00A0B-Schläuche$", fahrt.AlarmAbschnitt);
        Assert.Equal("Eingangsdruck an Pumpe 2: 1,5\u00A0bar", fahrt.AlarmDruck);
        fahrt.VerstandenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(string.Empty, fahrt.AlarmAbschnitt);
    }

    [Fact]
    public void Coming_back_to_an_unconfirmed_alarm_it_sounds_again()
    {
        var seite = _aufbau.MitPaket(_ => 500).OeffneUndStarte();
        _aufbau.Fahre(0, 2000, () => seite.Abfahren.IsAlarm);

        seite.Leave();
        Assert.False(_aufbau.Alarm.IsOn);
        seite.Enter();

        Assert.True(_aufbau.Alarm.IsOn);
    }

    [Fact]
    public void The_barometer_only_runs_while_it_gives_the_heights()
    {
        _aufbau.Barometer.Exists = true;
        var seite = _aufbau.MitPaket(_ => 500).OeffneUndStarte();

        Assert.False(_aufbau.Barometer.IsRunning);
        seite.Leave();
        seite.Enter();
        Assert.False(_aufbau.Barometer.IsRunning);
    }

    [Fact]
    public void A_recording_by_barometer_goes_on_with_it_and_says_so_at_the_end()
    {
        _aufbau.Barometer.Exists = true;
        var seite = _aufbau.Oeffne();
        var fahrt = seite.Abfahren;
        fahrt.StartenCommand.Execute(null);
        _aufbau.Barometer.Settle(950);
        _aufbau.Fix(0);
        seite.Leave();
        Assert.False(_aufbau.Barometer.IsRunning);

        seite.Enter();
        Assert.True(_aufbau.Barometer.IsRunning);

        // Nothing read since: this point has no height, and none is made up from the reading before.
        _aufbau.Fix(20);
        Assert.Null(fahrt.Strecke.Gelegt().Punkte[^1].Hoehe);
        Assert.DoesNotContain(fahrt.Strecke.Hinweise, h => h.Contains("Barometer", StringComparison.Ordinal));
        fahrt.BeendenCommand.Execute(null);

        Assert.Contains("Die Höhen kommen vom Barometer des Handys.", fahrt.Strecke.Hinweise);
        Assert.Null(fahrt.Status);
    }

    [Fact]
    public void The_height_of_a_pressure_follows_the_standard_atmosphere()
    {
        Assert.Equal(0, AbfahrenViewModel.Barometerhoehe(1013.25), precision: 6);
        Assert.Equal(988.5, AbfahrenViewModel.Barometerhoehe(900), precision: 0);
    }

    [Fact]
    public void With_a_pack_that_lacks_heights_it_says_where_to_load_them()
    {
        var fahrt = _aufbau.MitPaket(null).OeffneUndStarte().Abfahren;

        Assert.Equal($"{AbfahrenViewModel.OhneHoehenText} {PlanenViewModel.OhneHoehenText}", fahrt.Status);
        Assert.Null(fahrt.StatusAktion);
    }

    [Theory]
    [InlineData(10, 200, 0)] // Fast, but no longer than ten seconds.
    [InlineData(11, 200, 1)]
    [InlineData(60, 28, 0)] // Long, but only creeping along.
    [InlineData(60, 32, 1)]
    public void A_gap_takes_both_more_than_ten_seconds_and_more_than_thirty_metres(int sekunden, double meter, int luecken)
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;

        _aufbau.Uhr.Advance(TimeSpan.FromSeconds(sekunden));
        _aufbau.Fix(meter);

        Assert.Equal(luecken, fahrt.Strecke.Gelegt().Luecken.Count);
        Assert.Equal(luecken, fahrt.Karte.Marken.Count(m => m.Art == Markenart.Luecke));
    }

    [Fact]
    public void The_title_waits_for_the_gps_after_an_interruption()
    {
        var seite = _aufbau.MitPaket(_ => 500).OeffneUndStarte();
        _aufbau.Fix(20, genauigkeit: 4.3);
        Assert.Equal("AUFZEICHNUNG LÄUFT · GPS ± 5 M", seite.Abfahren.FahrtTitel);

        seite.Leave();
        seite.Enter();
        _aufbau.PruefeSeite();
        Assert.Equal("AUFZEICHNUNG WARTET AUF GPS", seite.Abfahren.FahrtTitel);

        // Not driven since, so the way to where the phone now is counts only once a fix came.
        seite.Abfahren.PumpeSetzenCommand.Execute(null);
        Assert.InRange(seite.Abfahren.Strecke.Geplant().Laenge, 19, 20);
    }

    [Fact]
    public void A_standing_phone_adds_no_length_until_the_end_takes_in_its_last_metres()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 100);
        _aufbau.Fix(109);
        _aufbau.Fix(118, genauigkeit: 25);
        _aufbau.Fix(500, isEarlier: true);
        Assert.InRange(fahrt.Strecke.Geplant().Laenge, 99, 100);

        _aufbau.Fix(108);
        fahrt.BeendenCommand.Execute(null);

        Assert.InRange(fahrt.Strecke.Geplant().Laenge, 107, 108);
    }

    [Fact]
    public void The_end_leaves_out_a_last_position_too_poor_to_use()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 100);
        _aufbau.Fix(200, genauigkeit: 31);

        fahrt.BeendenCommand.Execute(null);

        Assert.InRange(fahrt.Strecke.Geplant().Laenge, 99, 100);
    }

    [Fact]
    public void The_points_are_kept_every_five_seconds_and_at_once_on_leaving()
    {
        var seite = _aufbau.MitPaket(_ => 500).OeffneUndStarte();
        string? Gespeichert() => _aufbau.Speicher.Get("wasserfoerderung.fahrt.punkte");
        var anfang = Gespeichert();

        _aufbau.Fahre(0, 40);
        Assert.Equal(anfang, Gespeichert());
        _aufbau.Fahre(40, 50);
        var nachFuenf = Gespeichert();
        Assert.NotEqual(anfang, nachFuenf);
        _aufbau.Fahre(50, 70);
        Assert.Equal(nachFuenf, Gespeichert());

        seite.Leave();
        Assert.NotEqual(nachFuenf, Gespeichert());
    }

    [Fact]
    public void Heights_and_gaps_are_kept_with_the_points()
    {
        var fahrt = _aufbau.MitPaket(x => 500 + (0.05 * x)).OeffneUndStarte().Abfahren;
        _aufbau.Uhr.Advance(TimeSpan.FromSeconds(40));
        _aufbau.Fix(200);
        fahrt.BeendenCommand.Execute(null);

        var neu = _aufbau.Oeffne().Abfahren;

        Assert.True(neu.IsFertig);
        Assert.False(neu.Laeuft);
        Assert.True(neu.Einstellungen.IsFrei);
        Assert.Equal(At(200, 0).Longitude, neu.Karte.Map.Center.Longitude, precision: 5);
        Assert.Equal(fahrt.Strecke.LaengeText, neu.Strecke.LaengeText);
        Assert.Single(neu.Strecke.Gelegt().Luecken);
    }

    [Fact]
    public void A_pump_moved_after_the_drive_stays_moved_and_the_recording_goes_on_from_it()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 800);
        fahrt.BeendenCommand.Execute(null);
        fahrt.Strecke.VersetzenStartenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.False(fahrt.ZeigtStrecke);
        fahrt.Strecke.ZurueckVersetzenCommand.Execute(null);
        var pumpe = fahrt.Strecke.Geplant().Standorte[1];
        Assert.Equal(688, pumpe);

        Assert.Equal(pumpe, _aufbau.Oeffne().Abfahren.Strecke.Geplant().Standorte[1]);
        fahrt.FortsetzenCommand.Execute(null);

        Assert.False(fahrt.Strecke.IsVersetzen);
        Assert.False(fahrt.Einstellungen.IsFrei);
        Assert.True(_aufbau.Bildschirm.IsOn);
        Assert.Equal(pumpe, fahrt.Strecke.Geplant().Standorte[1]);
        Assert.True(_aufbau.Oeffne().Abfahren.Laeuft);
    }

    [Fact]
    public void Other_settings_after_the_drive_place_its_pumps_anew_and_keep_them()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 800);
        fahrt.BeendenCommand.Execute(null);

        fahrt.Einstellungen.Druecke[1].IsSelected = true;
        _aufbau.PruefeSeite();

        Assert.Equal(541, fahrt.Strecke.Geplant().Standorte[1]);
        Assert.Equal(541, _aufbau.Oeffne().Abfahren.Strecke.Geplant().Standorte[1]);
    }

    [Fact]
    public void Keeping_the_recording_closes_the_question()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        fahrt.BeendenCommand.Execute(null);
        fahrt.LoeschenCommand.Execute(null);
        Assert.True(fahrt.FragtLoeschen);

        fahrt.BehaltenCommand.Execute(null);
        Assert.False(fahrt.FragtLoeschen);
        Assert.True(fahrt.HasFahrt);

        fahrt.LoeschenCommand.Execute(null);
        fahrt.WirklichLoeschenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.False(fahrt.FragtLoeschen);
        Assert.True(fahrt.IsEinstellungen);
        Assert.Null(fahrt.Karte.Fix);
        Assert.Equal("AUFZEICHNUNG STARTEN", fahrt.StartLabel);
        Assert.Equal(string.Empty, _aufbau.Speicher.Get("wasserfoerderung.fahrt"));
    }

    [Fact]
    public void A_permission_taken_away_is_said_on_coming_back_and_the_button_tries_again()
    {
        var seite = _aufbau.MitPaket(_ => 500).OeffneUndStarte();
        seite.Leave();
        _aufbau.Gps.Access = LocationAccess.SwitchedOff;

        seite.Enter();
        _aufbau.PruefeSeite();

        Assert.Equal(Standortzugang.AusText, seite.Abfahren.Status);
        Assert.Equal("STANDORT EINSCHALTEN", seite.Abfahren.StatusAktion);
        Assert.False(_aufbau.Bildschirm.IsOn);
        Assert.True(seite.Abfahren.Laeuft);
        seite.Leave();
        Assert.Null(seite.Abfahren.StatusAktion);
    }

    [Fact]
    public void Status_and_alarm_are_read_out_but_not_the_search_that_changes_with_each_fix()
    {
        var seite = _aufbau.MitPaket(_ => 500).Oeffne();
        seite.IsAbfahren = true;
        seite.Abfahren.StartenCommand.Execute(null);
        _aufbau.Fix(0, genauigkeit: 50);
        _aufbau.Fix(0, genauigkeit: 40);
        Assert.Empty(_aufbau.Vorleser.Said);

        _aufbau.Fix(0);
        _aufbau.Fix(20, genauigkeit: 80);

        Assert.Equal([AbfahrenViewModel.UngenauText], _aufbau.Vorleser.Said);
        Assert.Empty(_aufbau.Vorleser.SaidAtOnce);
    }

    [Fact]
    public void A_confirmed_alarm_lets_the_user_look_at_the_plan_and_the_next_one_brings_them_back()
    {
        var seite = _aufbau.MitPaket(_ => 500).OeffneUndStarte();
        var bei = _aufbau.Fahre(0, 2000, () => seite.Abfahren.IsAlarm);
        seite.IsPlanen = true;
        _aufbau.Fahre(bei, bei + 30);
        Assert.True(seite.IsPlanen);
        seite.Abfahren.VerstandenCommand.Execute(null);

        _aufbau.Fahre(bei + 30, 3000, () => seite.Abfahren.IsAlarm);

        Assert.True(seite.IsAbfahren);
    }

    [Fact]
    public void Packs_that_cannot_be_read_are_said_first_and_without_a_button()
    {
        _aufbau.Pakete.InstalledFailure = new RegionPackException("Kartenpakete nicht lesbar.");
        _aufbau.Gps.Access = LocationAccess.Denied;
        var seite = _aufbau.Oeffne();

        seite.Abfahren.StartenCommand.Execute(null);
        seite.Planen.Karte.ZeigeStandortCommand.Execute(null);

        Assert.Equal("Kartenpakete nicht lesbar.", seite.Abfahren.Status);
        Assert.Null(seite.Abfahren.StatusAktion);
        Assert.Equal("Kartenpakete nicht lesbar.", seite.Planen.Status);
        Assert.Null(seite.Planen.StatusAktion);
    }
}
