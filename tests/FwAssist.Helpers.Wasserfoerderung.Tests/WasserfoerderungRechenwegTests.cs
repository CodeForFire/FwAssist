namespace FwAssist.Helpers.Wasserfoerderung.Tests;

public class WasserfoerderungRechenwegTests
{
    [Fact]
    public void Before_anything_is_typed_every_line_shows_its_rule()
    {
        Assert.Equal(
            [
                "Reibung je 100 m B-Schlauch: 600 l/min 0,7 bar, 800 l/min 1,2 bar, 1.000 l/min 1,7 bar, "
                    + "1.200 l/min 2,4 bar. Dazwischen gilt der höhere Wert.",
                "Reibung: Förderstrecke ÷ 100 m × Wert der Tabelle, aufgerundet auf 0,01 bar.",
                "Höhe: (Steigung − Gefälle) ÷ 10 m je bar, aufgerundet auf 0,01 bar.",
                "Druckverlust: Reibung + Höhe.",
                "Verfügbar je Pumpe: Ausgangsdruck − 1,5 bar Eingangsdruck der nächsten Pumpe − Reserve.",
                "Pumpenabstand: verfügbarer Druck ÷ Druckverlust × Förderstrecke, abgerundet auf ganze B-Schläuche von 20 m.",
                "Pumpen: Förderstrecke ÷ Pumpenabstand, aufgerundet auf ganze Pumpen.",
                WasserfoerderungRechenweg.SichereSeite,
            ],
            WasserfoerderungRechenweg.Foerderstrecke(null, null, null, null, null, null));
    }

    [Fact]
    public void The_users_numbers_are_worked_through_step_by_step()
    {
        Assert.Equal(
            [
                WasserfoerderungRechenweg.Tabelle,
                "Reibung: 1.260 m ÷ 100 m × 1,2 bar = 15,12 bar.",
                "Höhe: (43,2 m Steigung − 0 m Gefälle) ÷ 10 m je bar = 4,32 bar.",
                "Druckverlust: 15,12 bar + 4,32 bar = 19,44 bar.",
                "Verfügbar je Pumpe: 8 bar Ausgangsdruck − 1,5 bar Eingangsdruck der nächsten Pumpe − 0 bar Reserve = 6,5 bar.",
                "Pumpenabstand: 6,5 bar ÷ 19,44 bar × 1.260 m = 420 m, abgerundet auf ganze B-Schläuche von 20 m.",
                "Pumpen: 1.260 m ÷ 420 m = 3.",
                WasserfoerderungRechenweg.SichereSeite,
            ],
            WasserfoerderungRechenweg.Foerderstrecke(1260m, 43.2m, 0m, 800m, 8m, 0m));
    }

    [Fact]
    public void The_reserve_has_its_own_term_and_the_steps_after_it_use_what_is_left()
    {
        var zeilen = WasserfoerderungRechenweg.Foerderstrecke(1260m, 43.2m, 0m, 800m, 8m, 0.5m);

        Assert.Contains(
            "Verfügbar je Pumpe: 8 bar Ausgangsdruck − 1,5 bar Eingangsdruck der nächsten Pumpe − 0,5 bar Reserve = 6,0 bar.",
            zeilen);
        Assert.Contains(
            "Pumpenabstand: 6,0 bar ÷ 19,44 bar × 1.260 m = 380 m, abgerundet auf ganze B-Schläuche von 20 m.",
            zeilen);
        Assert.Contains("Pumpen: 1.260 m ÷ 380 m = 4, aufgerundet.", zeilen);
    }

    [Fact]
    public void A_reserve_that_is_missing_leaves_its_name_and_the_pumpenabstand_open()
    {
        var zeilen = WasserfoerderungRechenweg.Foerderstrecke(1260m, 43.2m, 0m, 800m, 8m, null);

        Assert.Contains(
            "Verfügbar je Pumpe: 8 bar Ausgangsdruck − 1,5 bar Eingangsdruck der nächsten Pumpe − Reserve.",
            zeilen);
        Assert.Contains(
            "Pumpenabstand: verfügbarer Druck ÷ 19,44 bar × 1.260 m, abgerundet auf ganze B-Schläuche von 20 m.",
            zeilen);
    }

    [Fact]
    public void A_step_that_was_rounded_says_so()
    {
        var zeilen = WasserfoerderungRechenweg.Foerderstrecke(1001m, 10.01m, 0m, 700m, 10m, 0m);

        Assert.Contains("Reibung: 1.001 m ÷ 100 m × 1,2 bar = 12,02 bar, aufgerundet.", zeilen);
        Assert.Contains("Höhe: (10,01 m Steigung − 0 m Gefälle) ÷ 10 m je bar = 1,01 bar, aufgerundet.", zeilen);
        Assert.Contains("Pumpen: 1.001 m ÷ 640 m = 2, aufgerundet.", zeilen);
    }

    [Fact]
    public void Gefaelle_is_taken_off_the_reibung()
    {
        var zeilen = WasserfoerderungRechenweg.Foerderstrecke(1000m, 0m, 20m, 800m, 8m, 0m);

        Assert.Contains("Höhe: (0 m Steigung − 20 m Gefälle) ÷ 10 m je bar = -2,00 bar.", zeilen);
        Assert.Contains("Druckverlust: 12,00 bar − 2,00 bar = 10,00 bar.", zeilen);
    }

    [Fact]
    public void A_loss_the_first_pump_covers_is_said_in_words()
    {
        var zeilen = WasserfoerderungRechenweg.Foerderstrecke(400m, 0m, 0m, 800m, 8m, 0m);

        Assert.Contains(
            "Pumpenabstand: 4,80 bar Druckverlust sind nicht mehr als 6,5 bar verfügbar. "
                + "Eine Pumpe schafft die ganze Förderstrecke von 400 m.",
            zeilen);
        Assert.Contains("Pumpen: 400 m ÷ 400 m = 1.", zeilen);
    }

    [Fact]
    public void A_way_too_steep_is_said_in_words_and_the_pumps_keep_their_rule()
    {
        var zeilen = WasserfoerderungRechenweg.Foerderstrecke(100m, 1000m, 0m, 600m, 8m, 0m);

        Assert.Contains(
            "Pumpenabstand: 6,5 bar ÷ 100,70 bar × 100 m ergibt weniger als einen B-Schlauch von 20 m.",
            zeilen);
        Assert.Contains("Pumpen: 100 m ÷ Pumpenabstand, aufgerundet auf ganze Pumpen.", zeilen);
    }

    [Fact]
    public void A_value_that_is_missing_leaves_its_name_and_the_steps_after_it_open()
    {
        var zeilen = WasserfoerderungRechenweg.Foerderstrecke(null, 5m, 0m, 800m, 8m, 0m);

        Assert.Contains("Reibung: Förderstrecke ÷ 100 m × 1,2 bar, aufgerundet auf 0,01 bar.", zeilen);
        Assert.Contains("Höhe: (5 m Steigung − 0 m Gefälle) ÷ 10 m je bar = 0,50 bar.", zeilen);
        Assert.Contains("Druckverlust: Reibung + 0,50 bar.", zeilen);
        Assert.Contains(
            "Pumpenabstand: 6,5 bar ÷ Druckverlust × Förderstrecke, abgerundet auf ganze B-Schläuche von 20 m.",
            zeilen);
    }

    [Fact]
    public void Above_the_table_the_reibung_keeps_its_rule()
    {
        var zeilen = WasserfoerderungRechenweg.Foerderstrecke(1000m, 0m, 0m, 1300m, 8m, 0m);

        Assert.Contains("Reibung: 1.000 m ÷ 100 m × Wert der Tabelle, aufgerundet auf 0,01 bar.", zeilen);
    }
}
