using FwAssist.AppLogic.Services;
using static FwAssist.Helpers.Wasserfoerderung.Tests.Beispiele;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

/// <summary>
/// The offene Schaltreihe with one Behälter at the Wasserabgabe (#304). On the flat 10 bar last 708 m
/// to a pump and 820 m into a Behälter: B line, 800 l/min, 1.2 bar on 100 m.
/// </summary>
public sealed class BehaelterTests : IDisposable
{
    private const string FrageAnDerEntnahme = "Die Pumpe an der Entnahme reicht bis zum Behälter. Pumpe 2 weglassen?";

    private readonly Aufbau _aufbau = new();

    public void Dispose() => _aufbau.Dispose();

    private static Foerderauftrag InBehaelter(decimal restdruck = 0.15m) => Auftrag(ausgangsdruck: 10m) with { Restdruck = restdruck };

    // As it was calculated before there was a choice: every section ends where 1.5 bar are left.
    private static List<int> Geschlossen(Foerderauftrag auftrag, Hoehenprofil profil)
    {
        List<int> standorte = [];
        var von = 0;
        while (von < profil.Laenge)
        {
            standorte.Add(von);
            var bis = Pumpenplaner.ReichtBis(auftrag, profil, von);
            if (bis == von)
            {
                break;
            }

            von = bis;
        }

        return standorte;
    }

    private AbfahrenViewModel Gefahren(double meter, bool behaelter = true, Func<double, double>? hoehe = null)
    {
        var seite = _aufbau.MitPaket(hoehe ?? (_ => 500)).Oeffne();
        seite.Einstellungen.Abgaben[behaelter ? 1 : 0].IsSelected = true;
        seite.IsAbfahren = true;
        seite.Abfahren.StartenCommand.Execute(null);
        _aufbau.Fix(0);
        _aufbau.Fahre(0, meter);
        seite.Abfahren.VerstandenCommand.Execute(null);
        return seite.Abfahren;
    }

    private AbfahrenViewModel Beendet(double meter, bool behaelter = true, Func<double, double>? hoehe = null)
    {
        var fahrt = Gefahren(meter, behaelter, hoehe);
        fahrt.BeendenCommand.Execute(null);
        _aufbau.PruefeSeite();
        return fahrt;
    }

    [Theory]
    [InlineData(820, new[] { 0 })]
    [InlineData(821, new[] { 0, 708 })]
    [InlineData(1500, new[] { 0, 708 })]
    [InlineData(1528, new[] { 0, 708 })]
    [InlineData(1529, new[] { 0, 708, 1416 })]
    [InlineData(1600, new[] { 0, 708, 1416 })]
    public void Only_the_last_section_is_longer_and_the_pumps_before_it_stay(int laenge, int[] standorte)
    {
        Assert.Equal(standorte, Pumpenplaner.Plane(InBehaelter(), Eben(laenge)).Standorte);
    }

    [Theory]
    [InlineData(0, 833)]
    [InlineData(0.15, 820)]
    [InlineData(1.5, 708)]
    public void The_restdruck_decides_how_far_the_last_pump_reaches(double restdruck, int meter)
    {
        var auftrag = InBehaelter((decimal)restdruck);

        Assert.True(Pumpenplaner.ReichtZurAbgabe(auftrag, Eben(meter), 0));
        Assert.False(Pumpenplaner.ReichtZurAbgabe(auftrag, Eben(meter + 1), 0));
        Assert.Equal(meter / 10 * 10, auftrag.LetzterAbstandInDerEbene);
    }

    [Fact]
    public void A_hilltop_before_a_lower_behaelter_still_needs_the_eingangsdruck()
    {
        // On the hilltop at 700 m 1.1 bar are left, at the Behälter 1.5.
        var profil = Hoehenprofil.Durch([(0, 500), (600, 500), (700, 505), (750, 495)]);

        Assert.False(Pumpenplaner.ReichtZurAbgabe(InBehaelter(), profil, 0));
        Assert.Equal(2, Pumpenplaner.Plane(InBehaelter(), profil).Pumpen);
    }

    [Fact]
    public void Below_the_eingangsdruck_the_behaelter_may_be_the_lowest_point_behind_a_hilltop()
    {
        // The same hilltop, but 1 bar at the Behälter.
        var profil = Hoehenprofil.Durch([(0, 500), (600, 500), (700, 505), (750, 500)]);

        Assert.Equal([0], Pumpenplaner.Plane(InBehaelter(), profil).Standorte);
        Assert.Equal(2, Pumpenplaner.Plane(Auftrag(ausgangsdruck: 10m), profil).Pumpen);
    }

    [Fact]
    public void Downhill_to_the_behaelter_one_pump_is_enough_as_long_as_the_way_holds_the_eingangsdruck()
    {
        var plan = Pumpenplaner.Plane(InBehaelter(), Hoehenprofil.Durch([(0, 500), (900, 470)]));

        Assert.Equal([0], plan.Standorte);
        Assert.Equal(2.2m, plan.Abschnitte[0].Enddruck);
        Assert.DoesNotContain(Foerderhinweise.Zu(plan), h => h.Contains("nächste Pumpe", StringComparison.Ordinal));
    }

    [Fact]
    public void Too_steep_for_the_next_pump_but_not_for_the_behaelter_is_no_dead_end()
    {
        // 90 m up leave 1 bar, too little for a pump and enough for a Behälter.
        var profil = Hoehenprofil.Durch([(0, 400), (1, 490)]);

        Assert.Equal(0, Pumpenplaner.Plane(Auftrag(ausgangsdruck: 10m), profil).ZuSteilAb);
        Assert.Null(Pumpenplaner.Plane(InBehaelter(), profil).ZuSteilAb);
    }

    [Fact]
    public void Pumps_the_user_moved_stay_and_the_last_section_counts_from_them()
    {
        Assert.Equal([0, 600], Pumpenplaner.Plane(InBehaelter(), Eben(1420), [600]).Standorte);
        Assert.Equal([0, 600, 1308], Pumpenplaner.Plane(InBehaelter(), Eben(1421), [600]).Standorte);
        Assert.Equal([0, 300], Pumpenplaner.Plane(InBehaelter(), Eben(500), [300]).Standorte);
    }

    [Fact]
    public void While_it_is_driven_every_section_is_calculated_to_a_pump()
    {
        Assert.Equal([0, 708], Pumpenplaner.Plane(InBehaelter(), Eben(800), offen: true).Standorte);
    }

    [Fact]
    public void At_a_pump_every_plan_is_the_one_it_was_before()
    {
        for (var laenge = 40; laenge <= 4000; laenge += 40)
        {
            var profil = Hoehenprofil.Durch([.. Enumerable.Range(0, (laenge / 40) + 1).Select(i => (i * 40.0, (double?)(500 + (15 * Math.Sin((i * 0.7) + laenge)))))]);
            foreach (var auftrag in new[] { 8m, 10m }.Select(druck => Auftrag(ausgangsdruck: druck)))
            {
                Assert.Equal(Geschlossen(auftrag, profil), Pumpenplaner.Plane(auftrag, profil).Standorte);
            }
        }
    }

    [Fact]
    public void The_sections_the_hints_and_the_working_name_the_behaelter()
    {
        var plan = Pumpenplaner.Plane(InBehaelter(), Eben(1500));

        Assert.Equal([Foerdervorgaben.VorDemBehaelter], Foerderhinweise.Zu(plan));

        var rechenweg = WasserfoerderungRechenweg.Zeilen(plan.Auftrag, plan);
        Assert.Contains("Letzter Abschnitt zum Behälter: 10 bar Ausgangsdruck − 0,15 bar Restdruck = 9,85 bar. Der Restdruck hebt das Wasser 1,5 m hoch, über den Rand des Behälters. Unterwegs müssen 1,5 bar bleiben, außer der Druck ist nirgends niedriger als am Behälter.", rechenweg);
        Assert.Contains("Pumpe 2 bis Behälter: Reibung 792\u00A0m × 1,2 ÷ 100 = 9,504 bar, Höhe ±0\u00A0m ÷ 10 = 0 bar. 10 − 9,504 − 0 = 0,496 bar, abgerundet 0,49.", rechenweg);
        Assert.Equal(Foerdervorgaben.SchaltreiheOffen, rechenweg[^1]);
    }

    [Fact]
    public void The_list_shows_the_pressure_at_the_behaelter_with_two_decimals()
    {
        var fahrt = Beendet(1500);
        fahrt.PumpeWeglassenCommand.Execute(null);

        var zeilen = fahrt.Strecke.Abschnitte;

        Assert.Equal(["Eingangsdruck an Pumpe 2:", "Druck am Behälter:"], zeilen.Select(z => z.DruckLabel));
        Assert.Matches("^1,[45]\u00A0bar$", zeilen[0].Druck);
        Assert.Matches("^0,[0-9]{2}\u00A0bar$", zeilen[1].Druck);
        Assert.Equal("0,15\u00A0bar", Anzeige.BarGenau(0.159m));
        Assert.Equal("−0,02\u00A0bar", Anzeige.BarGenau(-0.011m));
    }

    [Fact]
    public void A_pressure_of_two_decimals_is_not_called_rounded_and_zero_lifts_nothing()
    {
        var plan = Pumpenplaner.Plane(InBehaelter(0m), Eben(800));

        var rechenweg = WasserfoerderungRechenweg.Zeilen(plan.Auftrag, plan);

        Assert.Contains("Pumpe 1 bis Behälter: Reibung 800\u00A0m × 1,2 ÷ 100 = 9,6 bar, Höhe ±0\u00A0m ÷ 10 = 0 bar. 10 − 9,6 − 0 = 0,4 bar.", rechenweg);
        Assert.DoesNotContain(rechenweg, z => z.Contains("hebt das Wasser", StringComparison.Ordinal));
        var genau = Pumpenplaner.Plane(InBehaelter(), Hoehenprofil.Durch([(0, 500), (800, 502.5)]));
        Assert.Contains(WasserfoerderungRechenweg.Zeilen(genau.Auftrag, genau), z => z.EndsWith("= 0,15 bar.", StringComparison.Ordinal));
    }

    [Fact]
    public void The_restdruck_counts_as_the_default_when_empty_or_wrong_and_as_zero_only_when_typed()
    {
        var speicher = new InMemoryHelperSettings();
        var seite = new EinstellungenViewModel(speicher);
        Assert.Null(seite.Auftrag.Restdruck);
        Assert.False(seite.IsBehaelter);
        Assert.Equal(["AN PUMPE", "IN OFFENEN BEHÄLTER"], seite.Abgaben.Select(a => a.Label));
        Assert.Equal(["Wasserabgabe an Pumpe, geschlossene Schaltreihe", "Wasserabgabe in offenen Behälter, offene Schaltreihe"], seite.Abgaben.Select(a => a.Name));

        seite.Abgaben[1].IsSelected = true;
        Assert.True(seite.IsBehaelter);
        Assert.Equal("0,15", seite.Restdruck.Text);
        Assert.Equal(0.15m, seite.Auftrag.Restdruck);
        Assert.EndsWith(" Die letzte Pumpe reicht 820\u00A0m bis zum Behälter.", seite.AbstandErklaerung, StringComparison.Ordinal);
        Assert.Contains(seite.Rechenweg, z => z.EndsWith(" Bis zum Behälter: 9,85 bar ÷ 1,2 bar × 100 m, abgerundet 820\u00A0m.", StringComparison.Ordinal));

        foreach (var (text, bar) in new[] { ("0", 0m), (string.Empty, 0.15m), ("1,5", 1.5m), ("1,6", 0.15m), ("x", 0.15m), ("0,3", 0.3m) })
        {
            seite.Restdruck.Text = text;
            Assert.Equal(bar, seite.Auftrag.Restdruck);
        }

        Assert.Equal(seite.Auftrag, new EinstellungenViewModel(speicher).Auftrag);
        seite.Abgaben[0].IsSelected = true;
        Assert.Null(new EinstellungenViewModel(speicher).Auftrag.Restdruck);
        Assert.Single(seite.Abgaben, a => a.IsSelected);
    }

    [Fact]
    public void The_rim_in_the_explanation_is_what_the_default_lifts_the_water_over()
    {
        Assert.StartsWith("0,15 bar heben das Wasser über einen 1,5 m hohen Rand.", EinstellungenViewModel.RestdruckErklaerung, StringComparison.Ordinal);
    }

    [Fact]
    public async Task On_planen_the_mark_and_the_pumps_follow_the_choice_with_and_without_a_route()
    {
        var planen = _aufbau.MitPaket(_ => 500, [Way(1, 1, 2, (0, 0), (2500, 0)), Way(2, 3, 4, (0, 900), (100, 900))]).Oeffne().Planen;
        planen.Karte.TippeCommand.Execute(At(0, 0));
        planen.Karte.TippeCommand.Execute(At(800, 0));
        await planen.Berechnung;
        await planen.Strecke.Pruefung;
        Assert.Equal(2, planen.Strecke.Geplant().Pumpen);
        Assert.Equal("Abgabe", Assert.Single(planen.Karte.Marken, m => m.IsAbgabe).Text);

        planen.Einstellungen.Abgaben[1].IsSelected = true;
        await planen.Strecke.Pruefung;
        _aufbau.PruefeSeite();

        Assert.Equal(1, planen.Strecke.Geplant().Pumpen);
        var marke = Assert.Single(planen.Karte.Marken, m => m.IsBehaelter);
        Assert.Equal("Behälter", marke.Text);
        Assert.True(marke.IsTextLinks);
        Assert.False(marke.IsTextRechts);
        Assert.DoesNotContain(planen.Karte.Marken, m => m.IsAbgabe);

        // Kept, and calculated the same when the app is opened again.
        var neu = (await _aufbau.OeffneMitStrecke()).Planen;
        Assert.Equal(1, neu.Strecke.Geplant().Pumpen);

        // No way leads there: the mark is all there is.
        neu.WirklichLoeschenCommand.Execute(null);
        neu.Karte.TippeCommand.Execute(At(0, 0));
        neu.Karte.TippeCommand.Execute(At(50, 900));
        await neu.Berechnung;
        Assert.False(neu.Strecke.HasPlan);
        Assert.Single(neu.Karte.Marken, m => m.IsBehaelter);
        neu.Einstellungen.Abgaben[0].IsSelected = true;
        Assert.Single(neu.Karte.Marken, m => m.IsAbgabe);
        Assert.DoesNotContain(neu.Karte.Marken, m => m.IsBehaelter);
    }

    [Fact]
    public void While_driving_the_alarm_still_comes_where_the_next_pump_needs_its_eingangsdruck()
    {
        var seite = _aufbau.MitPaket(_ => 500).Oeffne();
        seite.Einstellungen.Abgaben[1].IsSelected = true;
        seite.IsAbfahren = true;
        seite.Abfahren.StartenCommand.Execute(null);
        _aufbau.Fix(0);

        _aufbau.Fahre(0, 2000, () => seite.Abfahren.IsAlarm);

        Assert.InRange(seite.Abfahren.Strecke.Geplant().Standorte[1], 700, 709);
        Assert.False(seite.Abfahren.HasWeglassfrage);
    }

    [Fact]
    public void At_the_end_it_asks_whether_the_last_pump_may_go_and_weglassen_removes_it()
    {
        var fahrt = Beendet(800);

        Assert.Equal(2, fahrt.Strecke.Geplant().Pumpen);
        Assert.Equal(FrageAnDerEntnahme, fahrt.Weglassfrage);
        Assert.Equal(FrageAnDerEntnahme, _aufbau.Vorleser.Said[^1]);
        Assert.DoesNotContain(FrageAnDerEntnahme, _aufbau.Vorleser.SaidAtOnce);
        Assert.False(fahrt.ZeigtStrecke);

        fahrt.PumpeWeglassenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.False(fahrt.HasWeglassfrage);
        Assert.True(fahrt.ZeigtStrecke);
        Assert.Equal([0], fahrt.Strecke.Geplant().Standorte);
        Assert.InRange(fahrt.Strecke.Geplant().Abschnitte[0].Enddruck, 0.15m, 0.6m);
        var neu = _aufbau.Oeffne().Abfahren;
        Assert.Equal([0], neu.Strecke.Geplant().Standorte);
        Assert.False(neu.HasWeglassfrage);

        // Without a question there is nothing to leave out.
        fahrt.PumpeWeglassenCommand.Execute(null);
        Assert.Equal([0], fahrt.Strecke.Geplant().Standorte);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Behalten_and_back_keep_the_pump(bool back)
    {
        var fahrt = Beendet(1500);
        Assert.Equal("Pumpe 2 reicht bis zum Behälter. Pumpe 3 weglassen?", fahrt.Weglassfrage);

        if (back)
        {
            Assert.True(fahrt.GeheZurueck());
        }
        else
        {
            fahrt.PumpeBehaltenCommand.Execute(null);
        }

        _aufbau.PruefeSeite();
        Assert.False(fahrt.HasWeglassfrage);
        Assert.True(fahrt.IsKarte);
        Assert.True(fahrt.ZeigtStrecke);
        Assert.Equal(3, fahrt.Strecke.Geplant().Pumpen);
        Assert.False(_aufbau.Oeffne().Abfahren.HasWeglassfrage);
    }

    [Fact]
    public void The_question_survives_the_app_being_killed()
    {
        Beendet(800);

        var neu = _aufbau.Oeffne().Abfahren;

        Assert.Equal(FrageAnDerEntnahme, neu.Weglassfrage);
        neu.PumpeWeglassenCommand.Execute(null);
        Assert.Equal([0], neu.Strecke.Geplant().Standorte);
    }

    [Theory]
    [InlineData(900, true)]
    [InlineData(800, false)]
    [InlineData(500, true)]
    public void It_does_not_ask_when_the_pump_is_needed_or_none_was_marked(double meter, bool behaelter)
    {
        var fahrt = Beendet(meter, behaelter);

        Assert.False(fahrt.HasWeglassfrage);
        Assert.True(fahrt.ZeigtStrecke);
        Assert.Equal(meter > 700 ? 2 : 1, fahrt.Strecke.Geplant().Pumpen);
    }

    [Fact]
    public void Recording_on_after_weglassen_brings_the_pump_back_with_the_alarm()
    {
        var fahrt = Beendet(800);
        var pumpe = fahrt.Strecke.Geplant().Standorte[1];
        fahrt.PumpeWeglassenCommand.Execute(null);

        fahrt.FortsetzenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.True(fahrt.IsAlarm);
        Assert.True(_aufbau.Alarm.IsOn);
        Assert.Equal(pumpe, fahrt.Strecke.Geplant().Standorte[1]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Recording_on_brings_back_every_pump_left_out_even_one_the_pressure_did_not_ask_for(bool neuGestartet)
    {
        var fahrt = Gefahren(200);
        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.Fahre(200, 400);
        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.Fahre(400, 600);
        var pumpen = fahrt.Strecke.Geplant().Standorte;
        fahrt.BeendenCommand.Execute(null);
        fahrt.PumpeWeglassenCommand.Execute(null);
        Assert.Equal([0], fahrt.Strecke.Geplant().Standorte);
        var seite = neuGestartet ? _aufbau.Oeffne().Abfahren : fahrt;
        var starts = _aufbau.Alarm.Starts;

        seite.FortsetzenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.Equal(pumpen, seite.Strecke.Geplant().Standorte);
        Assert.Equal("VERSTÄRKERPUMPEN 2 BIS 3", seite.AlarmTitel);
        Assert.Equal(starts + 1, _aufbau.Alarm.Starts);

        // Once they are back, they are ordinary pumps: finishing and going on adds nothing.
        seite.VerstandenCommand.Execute(null);
        seite.BeendenCommand.Execute(null);
        seite.PumpeBehaltenCommand.Execute(null);
        seite.FortsetzenCommand.Execute(null);
        Assert.False(seite.IsAlarm);
        Assert.Equal(pumpen, seite.Strecke.Geplant().Standorte);
    }

    [Fact]
    public void Other_settings_place_the_pumps_anew_and_a_pump_left_out_before_does_not_return()
    {
        var fahrt = Gefahren(200);
        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.Fahre(200, 400);
        fahrt.BeendenCommand.Execute(null);
        fahrt.PumpeWeglassenCommand.Execute(null);

        fahrt.Einstellungen.Abgaben[0].IsSelected = true;
        fahrt.FortsetzenCommand.Execute(null);

        Assert.False(fahrt.IsAlarm);
        Assert.Equal([0], fahrt.Strecke.Geplant().Standorte);
    }

    [Fact]
    public void Recording_on_other_settings_and_deleting_take_the_question_back()
    {
        var fahrt = Beendet(800);
        fahrt.FortsetzenCommand.Execute(null);
        Assert.False(fahrt.HasWeglassfrage);
        Assert.False(fahrt.IsAlarm);

        fahrt.BeendenCommand.Execute(null);
        Assert.True(fahrt.HasWeglassfrage);
        fahrt.Einstellungen.Abgaben[0].IsSelected = true;
        _aufbau.PruefeSeite();
        Assert.False(fahrt.HasWeglassfrage);
        fahrt.Einstellungen.Abgaben[1].IsSelected = true;
        _aufbau.PruefeSeite();
        Assert.False(fahrt.HasWeglassfrage);
        Assert.Equal([0], fahrt.Strecke.Geplant().Standorte);

        fahrt.WirklichLoeschenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.False(_aufbau.Oeffne().Abfahren.HasWeglassfrage);
        Assert.Equal(string.Empty, _aufbau.Speicher.Get("wasserfoerderung.fahrt.frage"));
    }

    [Fact]
    public void Weglassen_removes_the_pump_it_names_even_with_another_one_marked_at_the_very_end()
    {
        var fahrt = Gefahren(200);
        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.Fahre(200, 400);
        fahrt.PumpeSetzenCommand.Execute(null);
        fahrt.BeendenCommand.Execute(null);
        Assert.Equal(FrageAnDerEntnahme, fahrt.Weglassfrage);

        fahrt.PumpeWeglassenCommand.Execute(null);

        Assert.False(fahrt.HasWeglassfrage);
        Assert.Equal([0], fahrt.Strecke.Geplant().Standorte);

        // The one at the very end was never left out, but it stands behind the one that is back.
        var neu = _aufbau.Oeffne().Abfahren;
        neu.FortsetzenCommand.Execute(null);
        Assert.Equal("VERSTÄRKERPUMPEN 2 BIS 3", neu.AlarmTitel);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Weglassen_is_stored_before_the_page_says_so_and_handed_on_when_that_fails(bool lehntAb)
    {
        var speicher = new VerzoegerterSpeicher { LehntAb = lehntAb };
        using var aufbau = new Aufbau { Speicher = speicher };
        var seite = aufbau.MitPaket(_ => 500).Oeffne();
        seite.Einstellungen.Abgaben[1].IsSelected = true;
        seite.IsAbfahren = true;
        var fahrt = seite.Abfahren;
        fahrt.StartenCommand.Execute(null);
        aufbau.Fix(0);
        aufbau.Fahre(0, 800);
        fahrt.VerstandenCommand.Execute(null);
        fahrt.BeendenCommand.Execute(null);
        speicher.Schreibe();
        string? gespeichert = null;
        fahrt.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(fahrt.Weglassfrage) && !fahrt.HasWeglassfrage)
            {
                gespeichert ??= speicher.AufDemHandy("wasserfoerderung.fahrt.frage");
            }
        };

        fahrt.PumpeWeglassenCommand.Execute(null);

        Assert.NotNull(gespeichert);
        Assert.Equal(lehntAb, gespeichert.Contains("|offen|", StringComparison.Ordinal));
        speicher.Schreibe();
        Assert.DoesNotContain("|offen|", speicher.AufDemHandy("wasserfoerderung.fahrt.frage"), StringComparison.Ordinal);
    }

    [Fact]
    public void Several_pumps_that_are_not_needed_are_one_question_so_a_second_tap_removes_nothing_more()
    {
        var fahrt = Gefahren(200);
        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.Fahre(200, 400);
        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.Fahre(400, 600);
        fahrt.BeendenCommand.Execute(null);
        Assert.Equal("Die Pumpe an der Entnahme reicht bis zum Behälter. Pumpen 2 bis 3 weglassen?", fahrt.Weglassfrage);

        fahrt.PumpeWeglassenCommand.Execute(null);
        fahrt.PumpeWeglassenCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.False(fahrt.HasWeglassfrage);
        Assert.Equal([0], fahrt.Strecke.Geplant().Standorte);
        fahrt.FortsetzenCommand.Execute(null);
        Assert.Equal("VERSTÄRKERPUMPEN 2 BIS 3", fahrt.AlarmTitel);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void A_pump_marked_at_the_very_end_is_still_there_when_the_recording_goes_on(bool behaelter, bool neuGestartet)
    {
        var fahrt = Gefahren(400, behaelter);
        fahrt.PumpeSetzenCommand.Execute(null);
        fahrt.BeendenCommand.Execute(null);
        Assert.False(fahrt.HasWeglassfrage);
        var seite = neuGestartet ? _aufbau.Oeffne().Abfahren : fahrt;

        seite.FortsetzenCommand.Execute(null);
        _aufbau.Fahre(400, 600);

        // The crew never took it away, so there is nothing to tell.
        Assert.False(seite.IsAlarm);
        Assert.Equal(2, seite.Strecke.Geplant().Pumpen);
        Assert.InRange(seite.Strecke.Geplant().Standorte[1], 390, 400);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void What_was_left_out_of_another_recording_or_with_other_settings_does_not_return(bool andereFahrt)
    {
        var fahrt = Gefahren(200);
        fahrt.PumpeSetzenCommand.Execute(null);
        _aufbau.Fahre(200, 400);
        fahrt.BeendenCommand.Execute(null);
        fahrt.PumpeWeglassenCommand.Execute(null);

        // The app was killed between two writes, or an older version of it recorded another way.
        if (andereFahrt)
        {
            var punkte = _aufbau.Speicher.Get("wasserfoerderung.fahrt.punkte") ?? string.Empty;

            // As many points, but the last one is another.
            var vorletzter = punkte[..punkte.LastIndexOf(';')];
            _aufbau.Speicher.Set("wasserfoerderung.fahrt.punkte", vorletzter + vorletzter[vorletzter.LastIndexOf(';')..]);
        }
        else
        {
            _aufbau.Speicher.Set("wasserfoerderung.restdruck", "0,2");
        }

        var neu = _aufbau.Oeffne().Abfahren;
        neu.FortsetzenCommand.Execute(null);

        Assert.False(neu.IsAlarm);
        Assert.Equal([0], neu.Strecke.Geplant().Standorte);
    }

    /// <summary>As Android's: what is set is read back at once, and stored a moment later.</summary>
    private sealed class VerzoegerterSpeicher : IHelperSettings
    {
        private readonly InMemoryHelperSettings _handy = new();
        private readonly Dictionary<string, string> _offen = new(StringComparer.Ordinal);

        public bool LehntAb { get; init; }

        public string? AufDemHandy(string key) => _handy.Get(key);

        public void Schreibe()
        {
            _handy.Set([.. _offen]);
            _offen.Clear();
        }

        public string? Get(string key) => _offen.GetValueOrDefault(key) ?? _handy.Get(key);

        public void Set(string key, string value) => _offen[key] = value;

        public void Set(IReadOnlyList<KeyValuePair<string, string>> values)
        {
            foreach (var (key, value) in values)
            {
                _offen[key] = value;
            }
        }

        public bool TrySetNow(IReadOnlyList<KeyValuePair<string, string>> values)
        {
            if (LehntAb)
            {
                return false;
            }

            Set(values);
            Schreibe();
            return true;
        }
    }
}
