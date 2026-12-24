namespace FwAssist.Helpers.Wasserfoerderung.Tests;

public class WasserfoerderungRechnerTests
{
    // Fachinformation 03-014, Tabelle 3 (S. 11): gummierte B-Druckschläuche, bar je 100 m.
    [Theory]
    [InlineData(600, 0.7)]
    [InlineData(800, 1.2)]
    [InlineData(1000, 1.7)]
    [InlineData(1200, 2.4)]
    public void The_reibung_of_a_table_row_is_the_value_of_the_source(int foerderstrom, double barJe100Meter)
    {
        var reibung = WasserfoerderungRechner.Reibung(foerderstrom);

        Assert.NotNull(reibung);
        Assert.Equal(foerderstrom, reibung.LiterJeMinute);
        Assert.Equal((decimal)barJe100Meter, reibung.BarJe100Meter);
    }

    [Theory]
    [InlineData(1, 600)]
    [InlineData(599.9, 600)]
    [InlineData(600.1, 800)]
    [InlineData(801, 1000)]
    [InlineData(1001, 1200)]
    public void A_foerderstrom_between_two_rows_takes_the_higher_one(double foerderstrom, int row)
    {
        Assert.Equal(row, WasserfoerderungRechner.Reibung((decimal)foerderstrom)?.LiterJeMinute);
    }

    [Fact]
    public void Above_the_last_row_there_is_no_value_and_no_result()
    {
        Assert.Equal(1200m, WasserfoerderungRechner.MaxFoerderstrom);
        Assert.Null(WasserfoerderungRechner.Reibung(1200.1m));
        Assert.Null(WasserfoerderungRechner.Foerderstrecke(1000m, 0m, 0m, 1200.1m, 8m, 0m));
    }

    // Fachinformation 03-014, S. 9: 1,5 bar at the next pump's inlet leave 8,5 bar of 10 and 6,5 of 8.
    [Theory]
    [InlineData(10, 8.5)]
    [InlineData(8, 6.5)]
    public void The_available_pressure_is_the_ausgangsdruck_less_the_eingangsdruck(int ausgangsdruck, double verfuegbar)
    {
        Assert.Equal((decimal)verfuegbar, WasserfoerderungRechner.Verfuegbar(ausgangsdruck, 0m));
    }

    // The Reserve is the app's own assumption, held back on top of the source's Eingangsdruck.
    [Fact]
    public void A_reserve_is_taken_off_what_is_available()
    {
        Assert.Equal(0.5m, WasserfoerderungRechner.ReserveBar);
        Assert.Equal(6m, WasserfoerderungRechner.Verfuegbar(8m, WasserfoerderungRechner.ReserveBar));
        Assert.Equal(7.5m, WasserfoerderungRechner.Verfuegbar(10m, 1m));
    }

    // 19,44 bar on three pumps would use 6,48 of 6,5 bar. With the Reserve it takes a fourth.
    [Fact]
    public void The_reserve_shortens_the_pumpenabstand_and_can_take_another_pump()
    {
        var ergebnis = WasserfoerderungRechner.Foerderstrecke(1260m, 43.2m, 0m, 800m, 8m, 0.5m);

        Assert.NotNull(ergebnis);
        Assert.Equal(19.44m, ergebnis.DruckverlustBar);
        Assert.Equal(6m, ergebnis.VerfuegbarBar);
        Assert.Equal(380m, ergebnis.AbstandMeter);
        Assert.Equal(4, ergebnis.Pumpen);
    }

    // Fachinformation 03-014, Tabelle 4 (S. 32): Pumpenabstand in der Ebene, there rounded to "ca."
    // values and without a Reserve. Rounded down to whole B-Schläuche, each is at most one Schlauch below the source.
    [Theory]
    [InlineData(10, 600, 1210, 1200)]
    [InlineData(10, 800, 700, 700)]
    [InlineData(10, 1000, 500, 500)]
    [InlineData(10, 1200, 350, 340)]
    [InlineData(8, 600, 930, 920)]
    [InlineData(8, 800, 540, 540)]
    [InlineData(8, 1000, 380, 380)]
    [InlineData(8, 1200, 270, 260)]
    public void On_level_ground_without_a_reserve_the_pumpenabstand_is_the_sources_rounded_down_to_whole_schlaeuche(
        int ausgangsdruck, int foerderstrom, int quelle, int abstand)
    {
        var ergebnis = WasserfoerderungRechner.Foerderstrecke(5000m, 0m, 0m, foerderstrom, ausgangsdruck, 0m);

        Assert.NotNull(ergebnis);
        Assert.Equal(abstand, ergebnis.AbstandMeter);
        Assert.InRange(quelle - abstand, 0, 20);
    }

    // The numbers of the Fachinformation's own example (S. 46): 1.260 m, 43,2 m up, 800 l/min, 8 bar.
    [Fact]
    public void A_foerderstrecke_uphill_adds_reibung_and_hoehe_and_spreads_the_pumps()
    {
        var ergebnis = WasserfoerderungRechner.Foerderstrecke(1260m, 43.2m, 0m, 800m, 8m, 0m);

        Assert.NotNull(ergebnis);
        Assert.Equal(1.2m, ergebnis.Reibung.BarJe100Meter);
        Assert.Equal(15.12m, ergebnis.ReibungBar);
        Assert.Equal(4.32m, ergebnis.HoeheBar);
        Assert.Equal(19.44m, ergebnis.DruckverlustBar);
        Assert.Equal(6.5m, ergebnis.VerfuegbarBar);
        Assert.Equal(420m, ergebnis.AbstandMeter);
        Assert.Equal(3, ergebnis.Pumpen);
    }

    [Fact]
    public void Gefaelle_gives_pressure_back()
    {
        var ergebnis = WasserfoerderungRechner.Foerderstrecke(1000m, 0m, 20m, 800m, 8m, 0m);

        Assert.NotNull(ergebnis);
        Assert.Equal(-2m, ergebnis.HoeheBar);
        Assert.Equal(10m, ergebnis.DruckverlustBar);
        Assert.Equal(640m, ergebnis.AbstandMeter);
        Assert.Equal(2, ergebnis.Pumpen);
    }

    [Fact]
    public void Steigung_and_gefaelle_count_against_each_other()
    {
        Assert.Equal(1.5m, WasserfoerderungRechner.Hoehendruck(25m, 10m));
        Assert.Equal(-1.5m, WasserfoerderungRechner.Hoehendruck(10m, 25m));
    }

    [Theory]
    [InlineData(6.5, 1000)]
    [InlineData(6.49, 1000)]
    [InlineData(0, 1000)]
    [InlineData(-3, 1000)]
    public void A_loss_the_first_pump_covers_takes_one_pump_for_the_whole_way(double druckverlust, int strecke)
    {
        var abstand = WasserfoerderungRechner.Pumpenabstand(strecke, (decimal)druckverlust, 6.5m);

        Assert.Equal(strecke, abstand);
        Assert.Equal(1, WasserfoerderungRechner.Pumpen(strecke, strecke));
    }

    [Fact]
    public void A_loss_just_above_what_is_available_takes_a_second_pump()
    {
        Assert.Equal(980m, WasserfoerderungRechner.Pumpenabstand(1000m, 6.51m, 6.5m));
        Assert.Equal(2, WasserfoerderungRechner.Pumpen(1000m, 980m));
    }

    [Fact]
    public void Every_loss_rounds_up_to_a_hundredth_of_a_bar()
    {
        Assert.Equal(1.21m, WasserfoerderungRechner.Reibungsverlust(100.1m, 1.2m));
        Assert.Equal(1.2m, WasserfoerderungRechner.Reibungsverlust(100m, 1.2m));
        Assert.Equal(0.01m, WasserfoerderungRechner.Hoehendruck(0.01m, 0m));
        Assert.Equal(1.01m, WasserfoerderungRechner.Hoehendruck(10.01m, 0m));

        // Rounding up takes less from a gain, too.
        Assert.Equal(-1m, WasserfoerderungRechner.Hoehendruck(0m, 10.01m));
    }

    [Fact]
    public void The_pumpenabstand_rounds_down_to_whole_schlaeuche_and_the_pumps_round_up()
    {
        // 6,5 ÷ 12 × 1.000 m = 541,67 m.
        Assert.Equal(540m, WasserfoerderungRechner.Pumpenabstand(1000m, 12m, 6.5m));
        Assert.Equal(2, WasserfoerderungRechner.Pumpen(1000m, 540m));
        Assert.Equal(2, WasserfoerderungRechner.Pumpen(1080m, 540m));
        Assert.Equal(3, WasserfoerderungRechner.Pumpen(1081m, 540m));
    }

    [Fact]
    public void A_repeating_decimal_does_not_round_a_whole_figure_away()
    {
        // 1 ÷ 3 × 60 m is 20 m, not 19,999… rounded down to nothing.
        Assert.Equal(20m, WasserfoerderungRechner.Pumpenabstand(60m, 3m, 1m));

        // 300 m ÷ 100 m × 0,7 bar is 2,1 bar exactly.
        Assert.Equal(2.1m, WasserfoerderungRechner.Reibungsverlust(300m, 0.7m));
    }

    [Fact]
    public void A_way_too_steep_for_one_schlauch_per_pump_has_no_pumpenabstand()
    {
        // 6,5 bar ÷ 100,84 bar × 100 m = 6,4 m.
        var ergebnis = WasserfoerderungRechner.Foerderstrecke(100m, 1000m, 0m, 600m, 8m, 0m);

        Assert.NotNull(ergebnis);
        Assert.Equal(100.7m, ergebnis.DruckverlustBar);
        Assert.Null(ergebnis.AbstandMeter);
        Assert.Null(ergebnis.Pumpen);
    }

    [Fact]
    public void One_schlauch_per_pump_is_still_a_pumpenabstand()
    {
        // 6,5 bar ÷ 32,5 bar × 100 m = 20 m.
        Assert.Equal(20m, WasserfoerderungRechner.Pumpenabstand(100m, 32.5m, 6.5m));
        Assert.Null(WasserfoerderungRechner.Pumpenabstand(100m, 32.6m, 6.5m));
    }
}
