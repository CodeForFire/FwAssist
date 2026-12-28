using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

// Two pumps very close together are asked about first (#315), set on ABFAHREN or moved on either tab.
public sealed class AbstandsfrageTests : IDisposable
{
    private readonly Aufbau _aufbau = new();

    public void Dispose() => _aufbau.Dispose();

    private async Task<PlanenViewModel> Versetze(double laenge)
    {
        var planen = _aufbau.MitPaket(_ => 500, [Way(1, 1, 2, (0, 0), (2500, 0))]).Oeffne().Planen;
        planen.ZeigeKarteCommand.Execute(null);
        planen.Karte.TippeCommand.Execute(At(0, 0));
        planen.Karte.TippeCommand.Execute(At(laenge, 0));
        await planen.Berechnung;
        await planen.Strecke.Pruefung;
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        return planen;
    }

    // Pump 2 at 300 m, and the vehicle a few metres on.
    private AbfahrenViewModel FahreBisKurzNachPumpe2()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 300);
        fahrt.PumpeSetzenCommand.Execute(null);
        Assert.Null(fahrt.Strecke.Abstandsfrage);
        _aufbau.Fahre(300, 320);
        return fahrt;
    }

    [Fact]
    public void A_second_tap_on_pumpe_hier_setzen_asks_and_names_the_distance_and_the_pump()
    {
        var fahrt = FahreBisKurzNachPumpe2();

        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.Matches("^Nur (19|20)\u00A0m Schlauch bis Pumpe 2\\. Pumpe wirklich hier setzen\\?$", fahrt.Strecke.Abstandsfrage);
        Assert.Equal(fahrt.Strecke.Abstandsfrage, _aufbau.Vorleser.Said[^1]);
        Assert.DoesNotContain(fahrt.Strecke.Abstandsfrage, _aufbau.Vorleser.SaidAtOnce);
        Assert.Equal(2, fahrt.Strecke.Geplant().Pumpen);
        Assert.True(fahrt.ZeigtFahrt);
        Assert.False(fahrt.ZeigtFahrtknoepfe);
        Assert.False(fahrt.PumpeSetzenCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Abbrechen_and_back_set_no_pump_and_the_recording_goes_on(bool back)
    {
        var fahrt = FahreBisKurzNachPumpe2();
        fahrt.PumpeSetzenCommand.Execute(null);

        if (back)
        {
            Assert.True(fahrt.GeheZurueck());
        }
        else
        {
            fahrt.Strecke.NichtSetzenCommand.Execute(null);
        }

        _aufbau.PruefeSeite();
        Assert.False(fahrt.Strecke.HasAbstandsfrage);
        Assert.NotEqual(AbfahrenViewModel.ZurueckText, fahrt.Status);
        Assert.Equal(2, fahrt.Strecke.Geplant().Pumpen);
        Assert.True(fahrt.Laeuft);
        Assert.True(fahrt.PumpeSetzenCommand.CanExecute(null));

        // An answer that comes late sets nothing either.
        fahrt.Strecke.TrotzdemSetzenCommand.Execute(null);
        Assert.Equal(2, fahrt.Strecke.Geplant().Pumpen);
    }

    [Fact]
    public void Trotzdem_setzen_puts_the_pump_where_the_tap_was_although_the_vehicle_drove_on()
    {
        var fahrt = FahreBisKurzNachPumpe2();
        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.Fahre(320, 400);
        Assert.InRange(fahrt.Strecke.Geplant().Laenge, 398, 400);
        Assert.True(fahrt.Strecke.HasAbstandsfrage);

        fahrt.Strecke.TrotzdemSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.InRange(fahrt.Strecke.Geplant().Standorte[2], 318, 320);
        Assert.Equal(3, fahrt.Strecke.Geplant().Pumpen);
        Assert.False(fahrt.IsAlarm);
        Assert.False(fahrt.Strecke.HasAbstandsfrage);

        // It is kept like any other pump.
        var neu = _aufbau.Oeffne().Abfahren;
        Assert.Equal(fahrt.Strecke.Geplant().Standorte, neu.Strecke.Geplant().Standorte);
    }

    [Theory]
    [InlineData(98, true)]
    [InlineData(102, false)]
    public void The_pump_at_the_entnahme_counts_too(double bei, bool fragt)
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 80);
        _aufbau.Fix(bei);

        fahrt.PumpeSetzenCommand.Execute(null);

        Assert.Equal(fragt, fahrt.Strecke.HasAbstandsfrage);
        Assert.Equal(fragt ? 1 : 2, fahrt.Strecke.Geplant().Pumpen);
        if (fragt)
        {
            Assert.Contains("bis zur Pumpe an der Entnahme.", fahrt.Strecke.Abstandsfrage, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_alarm_sounds_over_an_open_question_and_takes_its_place()
    {
        var fahrt = FahreBisKurzNachPumpe2();
        fahrt.PumpeSetzenCommand.Execute(null);

        _aufbau.Fahre(320, 2000, () => fahrt.IsAlarm);

        Assert.True(_aufbau.Alarm.IsOn);
        Assert.False(fahrt.Strecke.HasAbstandsfrage);
        fahrt.VerstandenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.False(_aufbau.Alarm.IsOn);
        Assert.True(fahrt.ZeigtFahrtknoepfe);
        Assert.Equal(3, fahrt.Strecke.Geplant().Pumpen);
    }

    [Fact]
    public void A_tap_on_the_metres_the_pressure_runs_out_on_does_not_add_a_second_pump()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).OeffneUndStarte().Abfahren;
        _aufbau.Fahre(0, 700);
        _aufbau.Fix(709.9);
        Assert.False(fahrt.IsAlarm);

        fahrt.PumpeSetzenCommand.Execute(null);

        Assert.True(fahrt.IsAlarm);
        Assert.False(fahrt.Strecke.HasAbstandsfrage);
        Assert.Equal(2, fahrt.Strecke.Geplant().Pumpen);
    }

    [Fact]
    public async Task Moving_a_pump_back_asks_once_and_not_at_every_step()
    {
        var planen = await Versetze(1000);
        var strecke = planen.Strecke;
        while (!strecke.HasAbstandsfrage)
        {
            strecke.ZurueckVersetzenCommand.Execute(null);
        }

        _aufbau.PruefeSeite();
        Assert.Equal(108, strecke.Geplant().Standorte[1]);
        Assert.Equal("Nur 88\u00A0m Schlauch bis zur Pumpe an der Entnahme. Pumpe wirklich hier setzen?", strecke.Abstandsfrage);
        Assert.Equal(strecke.Abstandsfrage, _aufbau.Vorleser.Said[^1]);
        Assert.DoesNotContain(strecke.Abstandsfrage, _aufbau.Vorleser.SaidAtOnce);
        Assert.True(strecke.IsVersetzen);
        Assert.False(strecke.ZeigtVersetzen);
        Assert.Null(planen.Status);

        // The question waits for its answer; a tap on the map is none.
        planen.Karte.TippeCommand.Execute(At(400, 0));
        Assert.Equal(108, strecke.Geplant().Standorte[1]);

        strecke.TrotzdemSetzenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.Equal(88, strecke.Geplant().Standorte[1]);
        Assert.True(strecke.ZeigtVersetzen);
        strecke.ZurueckVersetzenCommand.Execute(null);
        Assert.Equal(68, strecke.Geplant().Standorte[1]);
        Assert.False(strecke.HasAbstandsfrage);
    }

    [Fact]
    public async Task A_pump_moved_again_later_is_asked_about_again_but_not_on_its_way_forward()
    {
        var strecke = (await Versetze(1000)).Strecke;
        while (!strecke.HasAbstandsfrage)
        {
            strecke.ZurueckVersetzenCommand.Execute(null);
        }

        strecke.TrotzdemSetzenCommand.Execute(null);
        strecke.ZurueckVersetzenCommand.Execute(null);
        strecke.VersetzenBeendenCommand.Execute(null);
        strecke.VersetzenStartenCommand.Execute(null);

        strecke.VorVersetzenCommand.Execute(null);
        Assert.False(strecke.HasAbstandsfrage);
        Assert.Equal(88, strecke.Geplant().Standorte[1]);

        strecke.ZurueckVersetzenCommand.Execute(null);
        Assert.True(strecke.HasAbstandsfrage);
        Assert.Equal(88, strecke.Geplant().Standorte[1]);
    }

    [Fact]
    public async Task A_tap_on_the_route_asks_below_100_m_and_not_at_100_m()
    {
        var planen = await Versetze(1000);
        planen.Karte.GeheZu(At(100, 0));

        var x = 103.0;
        while (!planen.Strecke.HasAbstandsfrage && x > 95)
        {
            x -= 0.25;
            planen.Karte.TippeCommand.Execute(At(x, 0));
        }

        Assert.Equal(SchlauchstreckeViewModel.NaheMeter, planen.Strecke.Geplant().Standorte[1]);
        Assert.StartsWith("Nur 99\u00A0m ", planen.Strecke.Abstandsfrage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Back_closes_the_question_first_and_keeps_the_pump_where_it_was()
    {
        var planen = await Versetze(1600);
        planen.Strecke.NaechstePumpeCommand.Execute(null);
        planen.Karte.GeheZu(At(740, 0));
        planen.Karte.TippeCommand.Execute(At(760, 0));
        Assert.Matches("bis Pumpe 2\\.", planen.Strecke.Abstandsfrage);

        Assert.True(planen.GeheZurueck());
        _aufbau.PruefeSeite();

        Assert.False(planen.Strecke.HasAbstandsfrage);
        Assert.Equal(3, planen.Strecke.Versetzt);
        Assert.Equal([0, 708, 1416], planen.Strecke.Geplant().Standorte);
        Assert.Equal(PlanenViewModel.VersetzenText, planen.Status);
    }

    [Fact]
    public async Task Other_settings_take_the_question_back()
    {
        var planen = await Versetze(1000);
        planen.Karte.GeheZu(At(50, 0));
        planen.Karte.TippeCommand.Execute(At(50, 0));
        Assert.True(planen.Strecke.HasAbstandsfrage);

        planen.Einstellungen.Foerderstroeme[0].IsSelected = true;
        _aufbau.PruefeSeite();

        Assert.False(planen.Strecke.HasAbstandsfrage);
    }

    [Fact]
    public void Pumps_a_steep_climb_puts_close_together_are_not_asked_about()
    {
        var fahrt = _aufbau.MitPaket(x => 500 + x).OeffneUndStarte().Abfahren;

        _aufbau.Fahre(0, 200, () => fahrt.IsAlarm);

        Assert.InRange(fahrt.Strecke.Geplant().Standorte[1], 60, 99);
        Assert.False(fahrt.Strecke.HasAbstandsfrage);
    }
}
