using static FwAssist.Helpers.Wasserfoerderung.Tests.Beispiele;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

public class WasserfoerderungRechenwegTests
{
    [Fact]
    public void Before_there_is_a_route_the_rules_are_shown()
    {
        var text = string.Join('\n', WasserfoerderungRechenweg.Zeilen(Auftrag(), null));

        Assert.Contains("8 bar Ausgangsdruck − 1,5 bar Eingangsdruck = 6,5 bar", text, StringComparison.Ordinal);
        Assert.Contains("abgerundet 540\u00A0m", text, StringComparison.Ordinal);
        Assert.Contains("10 m bergauf kosten 1 bar", text, StringComparison.Ordinal);
        Assert.Contains("4,42 l/m", text, StringComparison.Ordinal);
        Assert.Contains("geschlossene Schaltreihe", text, StringComparison.Ordinal);
    }

    [Fact]
    public void With_a_route_every_result_appears_in_the_explanation()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch(Formular), [350, 600, 920, 1120]);

        var zeilen = WasserfoerderungRechenweg.Zeilen(plan.Auftrag, plan);

        Assert.Contains("Pumpe 1 bis 2: Reibung 350\u00A0m × 1,2 ÷ 100 = 4,2 bar, Höhe +23\u00A0m ÷ 10 = 2,3 bar. 8 − 4,2 − 2,3 = 1,5 bar.", zeilen);
        Assert.Contains("Pumpe 5 bis Abgabe: Reibung 230\u00A0m × 1,2 ÷ 100 = 2,76 bar, Höhe +11\u00A0m ÷ 10 = 1,1 bar. 8 − 2,76 − 1,1 = 4,14 bar, abgerundet 4,1.", zeilen);
        var text = string.Join('\n', zeilen);
        Assert.All(plan.Abschnitte, a => Assert.Contains(Anzeige.Meter(a.Laenge), text, StringComparison.Ordinal));
        Assert.All(plan.Abschnitte, a => Assert.Contains(Anzeige.BarZahl(a.Enddruck), text, StringComparison.Ordinal));
        Assert.Contains("zusammen 69.", text, StringComparison.Ordinal);
        Assert.Contains("5 Pumpen × 2 = 10.", text, StringComparison.Ordinal);
        Assert.Contains("5 ÷ 3, aufgerundet 2.", text, StringComparison.Ordinal);
        Assert.Contains("1.350\u00A0m × 4,42 l/m = 5.967 l.", text, StringComparison.Ordinal);
        Assert.Contains("5.967 l ÷ 800 l/min, aufgerundet 8 min.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Downhill_the_height_is_added()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch([(0, 420), (100, 400)]));

        Assert.Contains(WasserfoerderungRechenweg.Zeilen(plan.Auftrag, plan), z => z.Contains("Höhe −20\u00A0m ÷ 10 = −2 bar. 8 − 1,2 + 2 = 8,8 bar.", StringComparison.Ordinal));
    }

    [Fact]
    public void A_hilltop_that_decides_is_named()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch([(0, 400), (200, 440), (400, 400)]));

        Assert.Contains(WasserfoerderungRechenweg.Zeilen(plan.Auftrag, plan), z => z.EndsWith("Unterwegs am wenigsten bei 200\u00A0m: 1,6\u00A0bar.", StringComparison.Ordinal));
    }

    [Fact]
    public void Parallel_lines_are_worked_through()
    {
        var auftrag = Auftrag(leitungen: 3, foerderstrom: 2000);
        var plan = Pumpenplaner.Plane(auftrag, Eben(100));

        var text = string.Join('\n', WasserfoerderungRechenweg.Zeilen(auftrag, plan));

        Assert.Contains("Je Leitung 2.000 l/min ÷ 3 = rund 667 l/min.", text, StringComparison.Ordinal);
        Assert.Contains("1,2 bar je 100 m bei 800 l/min im B-Schlauch, der nächsthöhere Tabellenwert", text, StringComparison.Ordinal);
        Assert.Contains("aufgerundet × 3 Leitungen, zusammen 15.", text, StringComparison.Ordinal);
        Assert.Contains("100\u00A0m × 4,42 l/m × 3 Leitungen = 1.326 l.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void An_f_line_names_the_assumed_length_and_the_row_its_friction_is_from()
    {
        var auftrag = Auftrag(Foerdervorgaben.F, foerderstrom: 1000);

        var zeilen = WasserfoerderungRechenweg.Zeilen(auftrag, Pumpenplaner.Plane(auftrag, Eben(120)));

        Assert.Contains("Schläuche: je Abschnitt Länge ÷ 50 m (angenommen), aufgerundet, zusammen 3.", zeilen);
        Assert.Contains("Reserveschläuche: 1 Pumpe × 2 = 2.", zeilen);
        Assert.Contains(zeilen, z => z.Contains("0,22 bar je 100 m bei 2.500 l/min im F-Schlauch, der nächsthöhere Tabellenwert", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, "±0\u00A0m")]
    [InlineData(23, "+23\u00A0m")]
    [InlineData(-4.5, "−4,5\u00A0m")]
    public void A_height_difference_carries_its_sign(double meter, string text) => Assert.Equal(text, Anzeige.Hoehe((decimal)meter));

    [Fact]
    public void A_pressure_rounds_down_below_zero_too()
    {
        Assert.Equal("1,5\u00A0bar", Anzeige.Bar(1.59m));
        Assert.Equal("−0,2\u00A0bar", Anzeige.Bar(-0.11m));
    }

    [Theory]
    [InlineData(0, "Keine Verstärkerpumpe")]
    [InlineData(1, "1\u00A0Verstärkerpumpe")]
    [InlineData(4, "4\u00A0Verstärkerpumpen")]
    public void The_pumps_are_counted_in_words(int anzahl, string text) => Assert.Equal(text, Anzeige.Verstaerkerpumpen(anzahl));
}
