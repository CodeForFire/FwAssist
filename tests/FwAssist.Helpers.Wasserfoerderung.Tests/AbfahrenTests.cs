using FwAssist.AppLogic.Services.Location;
using FwAssist.AppLogic.Services.Map;
using FwAssist.Testing;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

// The simulated drive of #14: B-Schlauch, 800 l/min, 10 bar, so 8.5 bar last 700 m on the flat.
public sealed class AbfahrenTests : IDisposable
{
    private readonly Aufbau _aufbau = new();

    public void Dispose() => _aufbau.Dispose();

    [Fact]
    public void On_the_flat_the_alarm_starts_as_the_pressure_runs_out_and_marks_the_pump_there()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        var abstand = fahrt.Einstellungen.Auftrag.AbstandInDerEbene;

        var bei = _aufbau.Fahre(0, 2000, () => fahrt.IsAlarm);

        Assert.Equal(700, abstand);
        Assert.InRange(bei, 700, 720);
        Assert.True(_aufbau.Alarm.IsOn);
        Assert.Equal("VERSTÄRKERPUMPE 2", fahrt.AlarmTitel);
        var pumpe = Assert.Single(fahrt.Strecke.Geplant().Standorte.Skip(1));
        Assert.InRange(pumpe, 700, 709);
        Assert.Contains("hinter dir", fahrt.AlarmText, StringComparison.Ordinal);
    }

    [Fact]
    public void Uphill_the_alarm_comes_earlier_by_what_the_height_takes()
    {
        // 5 m on 100 m take another 0.5 bar on 100 m: 8.5 bar at 1.7 bar on 100 m last 500 m.
        var fahrt = _aufbau.MitPaket(x => 500 + (0.05 * x)).OeffneUndStarte().Abfahren;

        _aufbau.Fahre(0, 2000, () => fahrt.IsAlarm);

        Assert.InRange(fahrt.Strecke.Geplant().Standorte[1], 495, 505);
        Assert.Null(fahrt.Status);
    }

    [Fact]
    public void The_alarm_sounds_until_it_is_confirmed_and_the_recording_goes_on_meanwhile()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        var bei = _aufbau.Fahre(0, 2000, () => fahrt.IsAlarm);

        bei = _aufbau.Fahre(bei, bei + 100);

        Assert.True(_aufbau.Alarm.IsOn);

        // The way follows the phone by up to one point.
        Assert.InRange(fahrt.Strecke.Geplant().Laenge, bei - 10, bei);

        fahrt.VerstandenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.False(_aufbau.Alarm.IsOn);
        Assert.False(fahrt.IsAlarm);
        Assert.True(fahrt.ZeigtFahrt);
    }

    [Fact]
    public void A_pump_stays_where_it_was_marked_and_the_next_one_counts_from_it()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        var bei = _aufbau.Fahre(0, 2000, () => fahrt.IsAlarm);
        var erste = fahrt.Strecke.Geplant().Standorte[1];
        fahrt.VerstandenCommand.Execute(null);
        _aufbau.PruefeSeite();

        _aufbau.Fahre(bei, 3000, () => fahrt.IsAlarm);

        Assert.Equal("VERSTÄRKERPUMPE 3", fahrt.AlarmTitel);
        Assert.Equal(erste, fahrt.Strecke.Geplant().Standorte[1]);
        Assert.InRange(fahrt.Strecke.Geplant().Standorte[2] - erste, 700, 709);
        Assert.Equal(2, _aufbau.Alarm.Starts);
    }

    [Fact]
    public void Two_pumps_passed_before_the_first_is_confirmed_are_both_named()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;

        _aufbau.Fahre(0, 1500);

        Assert.Equal("VERSTÄRKERPUMPEN 2 BIS 3", fahrt.AlarmTitel);
        Assert.Contains(" und ", fahrt.AlarmText, StringComparison.Ordinal);
    }

    [Fact]
    public void Pumpe_hier_setzen_starts_a_new_section_with_the_full_pressure()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 300);
        Assert.NotEqual("8,5\u00A0bar", fahrt.RestText);

        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.Equal("8,5\u00A0bar", fahrt.RestText);
        Assert.Equal(0, fahrt.Verbraucht, precision: 3);
        Assert.InRange(fahrt.Strecke.Geplant().Standorte[1], 299, 300);
        Assert.StartsWith("Seit Pumpe 2: 0", fahrt.SeitPumpeText, StringComparison.Ordinal);
        Assert.False(fahrt.PumpeSetzenCommand.CanExecute(null));
        Assert.False(_aufbau.Alarm.IsOn);

        _aufbau.Fahre(300, 2000, () => fahrt.IsAlarm);
        Assert.InRange(fahrt.Strecke.Geplant().Standorte[2], 999, 1009);
    }

    [Fact]
    public void The_drive_says_how_much_pressure_is_left_and_never_how_far_it_lasts()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;

        _aufbau.Fahre(0, 500);

        // 500 m at 1.2 bar on 100 m: 6 bar used, 2.5 left; the drive measures a hair under 500 m.
        Assert.Equal("2,5\u00A0bar", fahrt.RestText);
        Assert.Equal("6 von 8,5\u00A0bar verbraucht", fahrt.VerbrauchtText);
        Assert.Equal("AUFZEICHNUNG LÄUFT · GPS ± 4 M", fahrt.FahrtTitel);
        Assert.StartsWith("Seit der Entnahme: ", fahrt.SeitPumpeText, StringComparison.Ordinal);
    }

    [Fact]
    public void Beenden_makes_the_last_position_the_abgabe_and_frees_gps_screen_and_settings()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        Assert.Equal([WasserfoerderungModule.HelperId], _aufbau.Bildschirm.Holders);
        Assert.False(fahrt.Einstellungen.IsFrei);
        _aufbau.Fahre(0, 300);
        _aufbau.Fix(306);

        fahrt.BeendenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.True(fahrt.IsFertig);
        Assert.InRange(fahrt.Strecke.Geplant().Laenge, 305, 306);
        Assert.Contains(fahrt.Karte.Marken, m => m.IsAbgabe);
        Assert.False(_aufbau.Gps.IsRunning);
        Assert.False(_aufbau.Bildschirm.IsOn);
        Assert.True(fahrt.Einstellungen.IsFrei);
    }

    [Fact]
    public void The_start_waits_for_an_accurate_position_that_is_not_an_earlier_one()
    {
        var seite = _aufbau.MitPaket(_ => 500).Oeffne();
        var fahrt = seite.Abfahren;
        fahrt.StartenCommand.Execute(null);
        _aufbau.PruefeSeite();

        _aufbau.Fix(0, genauigkeit: 40);
        Assert.True(fahrt.Sucht);
        Assert.Contains("± 40 m", fahrt.Status, StringComparison.Ordinal);
        _aufbau.Fix(0, genauigkeit: 5, isEarlier: true);
        Assert.False(fahrt.Laeuft);

        _aufbau.Fix(0, genauigkeit: 15);
        Assert.True(fahrt.Laeuft);
    }

    [Fact]
    public void A_standing_vehicle_adds_no_hose_however_the_position_wanders()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;

        for (var i = 0; i < 200; i++)
        {
            _aufbau.Uhr.Advance(TimeSpan.FromSeconds(1));
            _aufbau.Fix((i % 2) * 6.0, (i % 3) * 3.0);
        }

        Assert.Equal(0, fahrt.Strecke.Geplant().Laenge);
    }

    [Fact]
    public void A_poor_position_adds_nothing_and_says_so()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;

        _aufbau.Fix(200, genauigkeit: 80);

        Assert.Equal(0, fahrt.Strecke.Geplant().Laenge);
        Assert.Equal(AbfahrenViewModel.UngenauText, fahrt.Status);
    }

    [Fact]
    public void A_stretch_without_gps_is_marked_as_a_gap_and_counts_as_the_luftlinie()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 100);

        _aufbau.Uhr.Advance(TimeSpan.FromSeconds(40));
        _aufbau.Fix(300);
        _aufbau.Fahre(300, 400);

        var (von, bis) = Assert.Single(fahrt.Strecke.Gelegt().Luecken);
        Assert.Equal(100, von, precision: 0);
        Assert.Equal(300, bis, precision: 0);
        Assert.InRange(fahrt.Strecke.Geplant().Laenge, 399, 400);
        Assert.Contains(fahrt.Karte.Marken, m => m.Art == Markenart.Luecke);
        Assert.Contains(fahrt.Strecke.Hinweise, h => h.Contains("fehlt die Aufzeichnung", StringComparison.Ordinal));
    }

    [Fact]
    public void The_map_follows_the_phone_until_the_user_moves_it_and_again_after_mein_standort()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 100);
        Assert.Equal(RoadFixtures.At(100, 0), fahrt.Karte.Map.Center);

        // What the map control reports for a pan.
        fahrt.Karte.Map.ChangeViewCommand.Execute(new MapViewChange(RoadFixtures.At(0, 300), 16));
        _aufbau.Fahre(100, 200);
        Assert.Equal(RoadFixtures.At(0, 300), fahrt.Karte.Map.Center);

        fahrt.Karte.ZeigeStandortCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(RoadFixtures.At(200, 0), fahrt.Karte.Map.Center);
        _aufbau.Fahre(200, 300);
        Assert.Equal(RoadFixtures.At(300, 0), fahrt.Karte.Map.Center);
    }

    [Fact]
    public void Leaving_the_helper_pauses_the_recording_and_coming_back_goes_on_with_a_gap()
    {
        var seite = _aufbau.MitPaket(_ => 500).OeffneUndStarte();
        _aufbau.Fahre(0, 100);

        seite.Leave();
        Assert.False(_aufbau.Gps.IsRunning);
        Assert.False(_aufbau.Bildschirm.IsOn);

        seite.Enter();
        Assert.True(_aufbau.Gps.IsRunning);
        Assert.True(_aufbau.Bildschirm.IsOn);
        _aufbau.Fix(200);

        Assert.Single(seite.Abfahren.Strecke.Gelegt().Luecken);
    }

    [Fact]
    public void A_recording_survives_the_app_being_killed_and_goes_on()
    {
        var seite = _aufbau.MitPaket(_ => 500).OeffneUndStarte();
        _aufbau.Fahre(0, 730);
        seite.Abfahren.VerstandenCommand.Execute(null);
        _aufbau.PruefeSeite();
        var vorher = seite.Abfahren.Strecke.Geplant();

        // Killed: nothing of the old page is told, a new one reads what was kept.
        var neu = _aufbau.Oeffne().Abfahren;

        Assert.True(neu.Laeuft);
        Assert.True(neu.IsKarte);
        Assert.Equal(vorher.Standorte, neu.Strecke.Geplant().Standorte);
        Assert.InRange(vorher.Laenge - neu.Strecke.Geplant().Laenge, -1, 1);
        Assert.False(neu.IsAlarm);
        Assert.False(neu.Einstellungen.IsFrei);
    }

    [Fact]
    public void An_alarm_nobody_confirmed_sounds_again_after_the_app_was_killed()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 2000, () => fahrt.IsAlarm);
        _aufbau.Alarm.Stop();

        var neu = _aufbau.Oeffne();

        Assert.True(neu.IsAbfahren);
        Assert.True(neu.Abfahren.IsAlarm);
        Assert.True(_aufbau.Alarm.IsOn);
    }

    [Fact]
    public void Without_heights_the_barometer_gives_the_differences()
    {
        _aufbau.Barometer.Exists = true;
        var seite = _aufbau.Oeffne();
        var fahrt = seite.Abfahren;
        fahrt.StartenCommand.Execute(null);
        _aufbau.PruefeSeite();
        _aufbau.Barometer.Settle(950);
        _aufbau.Fix(0);

        // About 9 m up for each hectopascal less, at this height.
        _aufbau.Uhr.Advance(TimeSpan.FromSeconds(1));
        _aufbau.Barometer.Settle(946);
        _aufbau.Fix(20);

        var plan = fahrt.Strecke.Geplant();
        Assert.InRange(plan.Profil.Unterschied(0, plan.Laenge), 34m, 37m);
        Assert.Equal(AbfahrenViewModel.BarometerText, fahrt.Status);
        fahrt.BeendenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.False(_aufbau.Barometer.IsRunning);
    }

    [Fact]
    public void With_neither_pack_nor_barometer_it_records_and_says_it_calculates_level()
    {
        var fahrt = _aufbau.OeffneUndStarte().Abfahren;

        _aufbau.Fahre(0, 2000, () => fahrt.IsAlarm);

        Assert.True(fahrt.IsAlarm);
        Assert.Equal(AbfahrenViewModel.OhneHoehenText, fahrt.Status);
        Assert.False(_aufbau.Barometer.IsRunning);
    }

    [Fact]
    public void A_refused_permission_is_said_and_leads_to_androids_settings()
    {
        _aufbau.Gps.Access = LocationAccess.Denied;
        var fahrt = _aufbau.Oeffne().Abfahren;

        fahrt.StartenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.True(fahrt.IsEinstellungen);
        Assert.False(fahrt.Sucht);
        Assert.Equal(Standortzugang.VerweigertText, fahrt.Status);
        fahrt.HandleStatusCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(1, _aufbau.Android.AppSettings);
    }

    [Fact]
    public void Before_asking_again_it_explains_what_the_position_is_for()
    {
        _aufbau.Gps.NeedsExplanation = true;
        var fahrt = _aufbau.Oeffne().Abfahren;

        fahrt.StartenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(0, _aufbau.Gps.Starts);
        Assert.Contains("nicht gesendet", fahrt.Status, StringComparison.Ordinal);

        fahrt.HandleStatusCommand.Execute(null);
        _aufbau.PruefeSeite();
        _aufbau.Fix(0);
        Assert.True(fahrt.Laeuft);
    }

    [Fact]
    public void Only_an_approximate_position_cannot_record()
    {
        _aufbau.Gps.IsApproximate = true;
        var fahrt = _aufbau.Oeffne().Abfahren;

        fahrt.StartenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.Equal(Standortzugang.UngefaehrText, fahrt.Status);
        Assert.False(_aufbau.Gps.IsRunning);
    }

    [Fact]
    public void Back_asks_once_before_it_leaves_a_running_recording()
    {
        var seite = _aufbau.MitPaket(_ => 500).OeffneUndStarte();
        seite.IsPlanen = true;

        Assert.True(seite.TryGoBack());
        Assert.True(seite.IsAbfahren);
        Assert.Equal(AbfahrenViewModel.ZurueckText, seite.Abfahren.Status);
        Assert.False(seite.TryGoBack());
    }

    [Fact]
    public void The_alarm_brings_its_page_to_the_front_and_is_said_at_once()
    {
        var seite = _aufbau.MitPaket(_ => 500).OeffneUndStarte();
        seite.IsPlanen = true;

        _aufbau.Fahre(0, 2000, () => seite.Abfahren.IsAlarm);

        Assert.True(seite.IsAbfahren);
        Assert.Contains(_aufbau.Vorleser.SaidAtOnce, t => t.StartsWith("VERSTÄRKERPUMPE 2, bei ", StringComparison.Ordinal));
    }

    [Fact]
    public void Deleting_asks_first_and_leaves_nothing_on_the_phone()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 300);
        fahrt.BeendenCommand.Execute(null);
        _aufbau.PruefeSeite();

        fahrt.LoeschenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.True(fahrt.HasFahrt);
        Assert.Equal(AbfahrenViewModel.LoeschText, _aufbau.Vorleser.Said[^1]);
        Assert.DoesNotContain(AbfahrenViewModel.LoeschText, _aufbau.Vorleser.SaidAtOnce);
        fahrt.WirklichLoeschenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.False(fahrt.HasFahrt);
        Assert.Empty(fahrt.Karte.Marken);
        Assert.False(_aufbau.Oeffne().Abfahren.HasFahrt);
        Assert.True(string.IsNullOrEmpty(_aufbau.Speicher.Get("wasserfoerderung.fahrt.punkte")));
    }

    [Fact]
    public void Weiter_aufzeichnen_goes_on_after_the_end_with_the_pumps_that_stand()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 730);
        fahrt.BeendenCommand.Execute(null);
        _aufbau.PruefeSeite();
        var pumpe = fahrt.Strecke.Geplant().Standorte[1];

        fahrt.FortsetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        _aufbau.Fahre(730, 900);

        Assert.True(fahrt.Laeuft);
        Assert.False(fahrt.IsAlarm);
        Assert.Equal(pumpe, fahrt.Strecke.Geplant().Standorte[1]);
        Assert.InRange(fahrt.Strecke.Geplant().Laenge, 890, 900);
    }

    [Theory]
    [InlineData("laeuft|Kartenpaket|700|1", "")]
    [InlineData("laeuft|Kartenpaket|700|1", "48.17,11.25,500;quatsch")]
    [InlineData("laeuft|Quatsch|700|1", "48.17,11.25,500")]
    [InlineData("laeuft", "48.17,11.25,500")]
    [InlineData("laeuft|Kartenpaket|700|1", "148.17,11.25,500")]
    public void A_damaged_recording_opens_as_none(string kopf, string punkte)
    {
        _aufbau.Speicher.Set("wasserfoerderung.fahrt", kopf);
        _aufbau.Speicher.Set("wasserfoerderung.fahrt.punkte", punkte);

        var fahrt = _aufbau.Oeffne().Abfahren;

        Assert.False(fahrt.HasFahrt);
        Assert.False(fahrt.Laeuft);
    }
}
