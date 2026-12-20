namespace FwAssist.Helpers.Seilwinde.Tests;

public class SeilwindeRechnerTests
{
    private static Untergrundklasse Klasse(Untergrund id) => Seilwindevorgaben.Untergruende.Single(u => u.Id == id);

    [Theory]
    [InlineData(Untergrund.FesterGrund, "0,4")]
    [InlineData(Untergrund.Wiese, "1,5")]
    [InlineData(Untergrund.Schotter, "2")]
    [InlineData(Untergrund.Acker, "2,5")]
    [InlineData(Untergrund.SchlammAchse, "10")]
    [InlineData(Untergrund.SchlammRaeder, "20")]
    [InlineData(Untergrund.SchlammAufbau, "30")]
    public void A_rolling_tonne_meets_the_Bergetabelles_Haft_und_Rollwiderstand(Untergrund untergrund, string kilonewton)
    {
        var widerstand = SeilwindeRechner.Widerstand(SeilwindeRechner.Gewichtskraft(1m), Klasse(untergrund).Faktor(Lastart.Rollt));

        Assert.Equal(decimal.Parse(kilonewton, System.Globalization.CultureInfo.GetCultureInfo("de-DE")), widerstand);
    }

    [Fact]
    public void In_Schlamm_a_sliding_load_takes_the_same_Faktor_and_on_firm_ground_more()
    {
        foreach (var klasse in Seilwindevorgaben.Untergruende)
        {
            if (klasse.IsSchlamm)
            {
                Assert.Equal(klasse.Rollt, klasse.Rutscht);
            }
            else
            {
                Assert.True(klasse.Rutscht > klasse.Rollt, klasse.Name);
            }
        }
    }

    // Bergetabelle, page 2, "Steigungswiderstand": the cells for 1, 2 and 4 t at 10°, 20° and 30°.
    // The table rounds down, so the helper may lie above it, never more than 0,5 kN.
    [Theory]
    [InlineData(1, 10, 1.7)]
    [InlineData(1, 20, 3.4)]
    [InlineData(1, 30, 5.0)]
    [InlineData(2, 10, 3.4)]
    [InlineData(2, 20, 6.8)]
    [InlineData(2, 30, 10.0)]
    [InlineData(4, 10, 6.8)]
    [InlineData(4, 20, 13.2)]
    [InlineData(4, 30, 20.0)]
    public void The_Neigung_matches_the_Bergetabelles_Steigungswiderstand_within_half_a_kilonewton(int tonnen, int grad, double tabelle)
    {
        var neigung = SeilwindeRechner.Neigung(SeilwindeRechner.Gewichtskraft(tonnen), grad);

        Assert.InRange((double)neigung, tabelle, tabelle + 0.5);
    }

    // PWT, page 16, "Zugkräfte (theor.) in % des Lastgewichtes (µ = 0,15)": µ = 0,15 is the Wiese.
    [Theory]
    [InlineData(0, 15)]
    [InlineData(10, 30)]
    [InlineData(20, 45)]
    [InlineData(30, 59)]
    [InlineData(45, 78)]
    [InlineData(60, 94)]
    public void The_Zugkraft_on_Wiese_never_falls_below_PWTs_slope_diagram(int grad, int prozent)
    {
        var ergebnis = SeilwindeRechner.Rechne(10m, Klasse(Untergrund.Wiese), Lastart.Rollt, grad, 500m);

        Assert.True(ergebnis.Zugkraft >= ergebnis.Gewichtskraft * prozent / 100m, $"{ergebnis.Zugkraft} kN at {grad}°");
    }

    [Fact]
    public void A_sine_that_lands_a_hair_above_a_tenth_is_not_pushed_up_a_whole_tenth() =>
        Assert.Equal(5.0m, SeilwindeRechner.Neigung(10m, 30m));

    [Fact]
    public void Level_ground_adds_nothing() => Assert.Equal(0m, SeilwindeRechner.Neigung(150m, 0m));

    [Theory]
    [InlineData(-1)]
    [InlineData(91)]
    public void A_Neigung_outside_0_to_90_degrees_is_refused(int grad) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SeilwindeRechner.Neigung(10m, grad));

    [Theory]
    [InlineData(1, "1")]
    [InlineData(2, "1,8")]
    [InlineData(3, "2,43")]
    public void Each_Rolle_loses_ten_percent(int straenge, string faktor) =>
        Assert.Equal(decimal.Parse(faktor, System.Globalization.CultureInfo.GetCultureInfo("de-DE")), SeilwindeRechner.Uebersetzung(straenge));

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Only_one_to_three_strands_are_worked_out(int straenge) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SeilwindeRechner.Uebersetzung(straenge));

    [Fact]
    public void What_a_device_delivers_rounds_down_and_what_the_load_needs_rounds_up()
    {
        Assert.Equal(38.8m, SeilwindeRechner.Leistung(16m, 3));
        Assert.Equal(9.3m, SeilwindeRechner.Seilkraft(16.6m, 2));
    }

    [Fact]
    public void The_worked_example_of_the_issue_comes_out_as_printed()
    {
        var e = SeilwindeRechner.Rechne(1.5m, Klasse(Untergrund.SchlammAchse), Lastart.Rollt, 6m, 16m);

        Assert.Equal(15.0m, e.Gewichtskraft);
        Assert.Equal(15.0m, e.Widerstand);
        Assert.Equal(1.6m, e.Neigung);
        Assert.Equal(16.6m, e.Zugkraft);
        Assert.Equal(new[] { 16m, 28.8m, 38.8m }, e.Leistungen);
        Assert.Equal(Umlenkung.LoseRolle, e.Umlenkung);
        Assert.Equal(2, e.Straenge);
        Assert.Equal(9.3m, e.Seilkraft);
        Assert.Equal(9.3m, e.Festpunkt);
        Assert.Equal(0m, e.Fehlt);
        Assert.Equal(7.5m, e.Aufrichten);
    }

    [Fact]
    public void A_sliding_load_on_firm_ground_takes_its_own_Faktor()
    {
        var rollt = SeilwindeRechner.Rechne(1.5m, Klasse(Untergrund.FesterGrund), Lastart.Rollt, 0m, 50m);
        var rutscht = SeilwindeRechner.Rechne(1.5m, Klasse(Untergrund.FesterGrund), Lastart.Rutscht, 0m, 50m);

        Assert.Equal(0.6m, rollt.Zugkraft);
        Assert.Equal(10.5m, rutscht.Zugkraft);
    }

    // The boundaries of the four states: exactly where the rounded capacity of 1, 2 or 3 strands
    // meets the Zugkraft. 16 kN delivers 16,0, 28,8 and 38,8 kN; on fester Grund a rolling load
    // needs 0,4 kN per t, so the Gewicht picks the Zugkraft to a tenth.
    [Theory]
    [InlineData(40, Umlenkung.Direkt, 0, 1)]
    [InlineData(40.25, Umlenkung.LoseRolle, 0, 2)]
    [InlineData(72, Umlenkung.LoseRolle, 0, 2)]
    [InlineData(72.25, Umlenkung.ZweiRollen, 0.1, 3)]
    [InlineData(97, Umlenkung.ZweiRollen, 10.0, 3)]
    [InlineData(97.25, Umlenkung.ReichtNicht, 0.1, 0)]
    public void The_state_changes_exactly_where_the_device_stops_reaching(
        double tonnen, Umlenkung umlenkung, double fehlt, int straenge)
    {
        var e = SeilwindeRechner.Rechne((decimal)tonnen, Klasse(Untergrund.FesterGrund), Lastart.Rollt, 0m, 16m);

        Assert.Equal(umlenkung, e.Umlenkung);
        Assert.Equal((decimal)fehlt, e.Fehlt);
        Assert.Equal(straenge, e.Straenge);
        Assert.Equal(straenge == 0, e.Seilkraft is null);
    }

    [Fact]
    public void The_feste_Rolle_of_two_Rollen_carries_two_strands()
    {
        var e = SeilwindeRechner.Rechne(1.7m, Klasse(Untergrund.SchlammRaeder), Lastart.Rollt, 6m, 16m);

        Assert.Equal(35.8m, e.Zugkraft);
        Assert.Equal(Umlenkung.ZweiRollen, e.Umlenkung);
        Assert.Equal(7.0m, e.Fehlt);
        Assert.Equal(14.8m, e.Seilkraft);
        Assert.Equal(29.6m, e.Festpunkt);
    }

    [Fact]
    public void A_direct_pull_has_no_Festpunkt()
    {
        var e = SeilwindeRechner.Rechne(1.5m, Klasse(Untergrund.Wiese), Lastart.Rollt, 0m, 16m);

        Assert.Equal(Umlenkung.Direkt, e.Umlenkung);
        Assert.Equal(e.Zugkraft, e.Seilkraft);
        Assert.Null(e.Festpunkt);
    }

    [Fact]
    public void Nothing_reaching_leaves_no_Seilkraft_and_no_Festpunkt()
    {
        var e = SeilwindeRechner.Rechne(1.5m, Klasse(Untergrund.SchlammAufbau), Lastart.Rollt, 10m, 16m);

        Assert.Equal(47.7m, e.Zugkraft);
        Assert.Equal(Umlenkung.ReichtNicht, e.Umlenkung);
        Assert.Equal(8.9m, e.Fehlt);
        Assert.Null(e.Seilkraft);
        Assert.Null(e.Festpunkt);
    }

    [Theory]
    [InlineData("9,81", "1,0")]
    [InlineData("9,82", "1,1")]
    [InlineData("16,6", "1,7")]
    public void A_force_asks_for_its_Tragfaehigkeit_at_9_81_kN_per_t_rounded_up(string kilonewton, string tonnen) =>
        Assert.Equal(
            decimal.Parse(tonnen, System.Globalization.CultureInfo.GetCultureInfo("de-DE")),
            SeilwindeRechner.Tragfaehigkeit(decimal.Parse(kilonewton, System.Globalization.CultureInfo.GetCultureInfo("de-DE"))));

    [Theory]
    [InlineData(0, "1,0", Rundschlingenfarbe.Violett)]
    [InlineData(0, "1,1", Rundschlingenfarbe.Gruen)]
    [InlineData(1, "1,6", Rundschlingenfarbe.Gruen)]
    [InlineData(1, "1,7", Rundschlingenfarbe.Gelb)]
    [InlineData(2, "2,0", Rundschlingenfarbe.Violett)]
    [InlineData(2, "20,0", Rundschlingenfarbe.Orange)]
    public void The_smallest_Rundschlinge_that_carries_it_is_chosen(int art, string tonnen, Rundschlingenfarbe farbe)
    {
        var t = decimal.Parse(tonnen, System.Globalization.CultureInfo.GetCultureInfo("de-DE"));

        Assert.Equal(farbe, SeilwindeRechner.KleinsteRundschlinge(t, Seilwindevorgaben.Anschlagarten[art])?.Farbe);
    }

    [Fact]
    public void Past_an_orange_Rundschlinge_there_is_none() =>
        Assert.Null(SeilwindeRechner.KleinsteRundschlinge(10.1m, Seilwindevorgaben.Anschlagarten[0]));

    [Fact]
    public void The_Rundschlingen_climb_in_Tragfaehigkeit_as_DIN_EN_1492_2_lists_them() =>
        Assert.Equal(
            [1m, 2m, 3m, 4m, 5m, 6m, 8m, 10m],
            Seilwindevorgaben.Rundschlingen.Select(r => r.Tonnen));
}
