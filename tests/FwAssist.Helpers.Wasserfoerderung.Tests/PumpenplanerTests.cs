using static FwAssist.Helpers.Wasserfoerderung.Tests.Beispiele;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

public class PumpenplanerTests
{
    // Fachinformation 03-014, table 3.
    [Theory]
    [InlineData(600, 0.7)]
    [InlineData(800, 1.2)]
    [InlineData(1000, 1.7)]
    [InlineData(1200, 2.4)]
    public void The_friction_of_a_b_line_is_that_of_table_3(int foerderstrom, double bar)
    {
        Assert.Equal((decimal)bar, Auftrag(foerderstrom: foerderstrom).Reibung.BarJe100Meter);
    }

    // Fachinformation 03-014, table 4. It rounds the 928 m for 600 l/min at 8 bar up to 930; the
    // spacing here must not exceed what the pressure allows.
    [Theory]
    [InlineData(600, 10, 1210)]
    [InlineData(800, 10, 700)]
    [InlineData(1000, 10, 500)]
    [InlineData(1200, 10, 350)]
    [InlineData(600, 8, 920)]
    [InlineData(800, 8, 540)]
    [InlineData(1000, 8, 380)]
    [InlineData(1200, 8, 270)]
    public void The_spacing_on_the_flat_is_that_of_table_4_and_never_longer_than_the_pressure_allows(int foerderstrom, int druck, int meter)
    {
        var auftrag = Auftrag(foerderstrom: foerderstrom, ausgangsdruck: druck);

        Assert.Equal(meter, auftrag.AbstandInDerEbene);
        Assert.True(auftrag.ReibungAuf(meter) <= auftrag.Verfuegbar);
    }

    [Theory]
    [InlineData(1000, 2830)]
    [InlineData(1500, 1410)]
    [InlineData(2000, 850)]
    [InlineData(2500, 530)]
    [InlineData(3000, 360)]
    public void The_spacing_of_an_a_line_follows_its_friction(int foerderstrom, int meter)
    {
        Assert.Equal(meter, Auftrag(Foerdervorgaben.A, foerderstrom: foerderstrom, ausgangsdruck: 10m).AbstandInDerEbene);
    }

    [Theory]
    [InlineData(1000, 3860)] // No row of its own: the next higher one, 2500.
    [InlineData(2000, 3860)]
    [InlineData(2500, 3860)]
    [InlineData(3500, 2070)]
    [InlineData(4000, 1130)]
    [InlineData(4500, 1130)]
    public void The_spacing_of_an_f_line_follows_its_friction(int foerderstrom, int meter)
    {
        Assert.Equal(meter, Auftrag(Foerdervorgaben.F, foerderstrom: foerderstrom, ausgangsdruck: 10m).AbstandInDerEbene);
    }

    [Fact]
    public void The_forms_worked_example_comes_out_with_its_pumps_at_its_stations()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch(Formular), [350, 600, 920, 1120]);

        Assert.Equal([0, 350, 600, 920, 1120], plan.Standorte);
        Assert.Equal([1.50m, 1.60m, 1.56m, 1.80m, 4.14m], plan.Abschnitte.Select(a => a.Enddruck));
        Assert.Equal([23m, 34m, 26m, 38m, 11m], plan.Abschnitte.Select(a => a.Hoehe));
        Assert.Equal([18, 13, 16, 10, 12], plan.Abschnitte.Select(a => a.Schlaeuche));
        Assert.Equal(69, plan.Schlaeuche);
        Assert.Equal(2, plan.Reservepumpen);
        Assert.Equal(10, plan.Reserveschlaeuche);
        Assert.Equal(4, plan.Verstaerkerpumpen);
        Assert.Null(plan.ZuSteilAb);
    }

    // The form looks at its stations only, so each of its pumps stands at the last one the pressure
    // reaches. The calculation reaches that station too, but not the next.
    [Theory]
    [InlineData(0, 350, 500)]
    [InlineData(350, 600, 900)]
    [InlineData(600, 920, 1100)]
    [InlineData(920, 1120, 1350)]
    public void From_each_pump_of_the_form_the_pressure_reaches_the_next_and_not_the_station_after(int von, int pumpe, int danach)
    {
        var bis = Pumpenplaner.ReichtBis(Auftrag(), Hoehenprofil.Durch(Formular), von);

        Assert.InRange(bis, pumpe, danach - 1);
    }

    [Fact]
    public void The_form_needs_as_many_pumps_when_they_are_placed_by_the_metre()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch(Formular));

        Assert.Equal(5, plan.Pumpen);
        Assert.All(plan.Abschnitte, a => Assert.True(a.NiedrigsterDruck >= 1.5m));
        Assert.Equal(1350, plan.Abschnitte[^1].Bis);
    }

    [Fact]
    public void On_the_flat_the_pumps_stand_at_even_distances()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Eben(1200));

        Assert.Equal([0, 541, 1082], plan.Standorte);
    }

    [Fact]
    public void A_hilltop_in_the_middle_of_a_section_brings_the_pump_forward()
    {
        // 45 m up over 200 m and down again: at the far foot the pressure would do, on top it does not.
        var profil = Hoehenprofil.Durch([(0, 400), (200, 445), (400, 400)]);

        var plan = Pumpenplaner.Plane(Auftrag(), profil);

        Assert.True(Pumpenplaner.DruckBei(Auftrag(), profil, 0, 400) > 1.5m);
        Assert.Equal(2, plan.Pumpen);
        Assert.InRange(plan.Standorte[1], 180, 200);
    }

    [Fact]
    public void A_hilltop_the_pressure_just_clears_is_named_as_the_lowest_point()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch([(0, 400), (200, 440), (400, 400)]));

        var abschnitt = Assert.Single(plan.Abschnitte);
        Assert.Equal(200, abschnitt.NiedrigsterBei);
        Assert.Equal(1.6m, abschnitt.NiedrigsterDruck);
        Assert.Equal(3.2m, abschnitt.Enddruck);
    }

    [Fact]
    public void A_long_descent_needs_no_pump_and_warns_of_the_pressure()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch([(0, 600), (1000, 400)]));

        var abschnitt = Assert.Single(plan.Abschnitte);
        Assert.Equal(16m, abschnitt.HoechsterDruck);
        Assert.Contains(Foerderhinweise.Zu(plan), h => h.Contains("auf bis zu 28 bar, mehr als die 16 bar", StringComparison.Ordinal));
    }

    [Fact]
    public void A_descent_the_schlauch_stands_still_asks_for_a_look_at_the_next_pump()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch([(0, 600), (200, 550)]));

        Assert.Equal((10.6m, 13m), (plan.Abschnitte[0].HoechsterDruck, plan.Abschnitte[0].Ruhedruck));
        Assert.Equal(["Bergab steigt der Druck hinter Pumpe 1 auf bis zu 10,6 bar. Prüfen, was die nächste Pumpe verträgt."], Foerderhinweise.Zu(plan));
    }

    [Fact]
    public void A_route_shorter_than_one_schlauch_takes_one_pump_and_one_schlauch()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Eben(12.4));

        Assert.Equal(13, plan.Laenge);
        Assert.Equal(1, plan.Pumpen);
        Assert.Equal(1, plan.Schlaeuche);
        Assert.Equal(1, plan.Fuellminuten);
    }

    [Fact]
    public void A_route_of_no_length_has_no_pump()
    {
        Assert.Empty(Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch([])).Abschnitte);
        Assert.Empty(Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch([(0, 400)])).Abschnitte);
    }

    [Fact]
    public void Parallel_lines_share_the_flow_and_multiply_the_schlaeuche_but_not_the_pumps()
    {
        // 1600 l/min over two lines are 800 in each.
        var eine = Pumpenplaner.Plane(Auftrag(), Eben(1000));
        var zwei = Pumpenplaner.Plane(Auftrag(leitungen: 2, foerderstrom: 1600), Eben(1000));

        Assert.Equal(eine.Standorte, zwei.Standorte);
        Assert.Equal(eine.Schlaeuche * 2, zwei.Schlaeuche);
        Assert.Equal(eine.Reserveschlaeuche * 2, zwei.Reserveschlaeuche);
        Assert.Contains(Foerderhinweise.Zu(zwei), h => h.Contains("FP 16/8", StringComparison.Ordinal));
    }

    [Fact]
    public void A_flow_between_two_table_values_uses_the_next_higher_one()
    {
        Assert.Equal(1.2m, Auftrag(leitungen: 3, foerderstrom: 1900).Reibung.BarJe100Meter);
        Assert.Equal(0.7m, Auftrag(leitungen: 2, foerderstrom: 800).Reibung.BarJe100Meter);
    }

    [Fact]
    public void A_flow_above_the_table_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Auftrag(foerderstrom: 1300).Reibung);
    }

    // 1350 m of B hose at 800 l/min: 5967 l in 7.5 minutes (#14).
    [Fact]
    public void The_filling_time_is_the_water_in_all_lines_by_the_flow_in_full_minutes()
    {
        var b = Pumpenplaner.Plane(Auftrag(), Eben(1350));
        var a = Pumpenplaner.Plane(Auftrag(Foerdervorgaben.A, foerderstrom: 1500), Eben(2000));
        var f = Pumpenplaner.Plane(Auftrag(Foerdervorgaben.F, foerderstrom: 2500), Eben(1000));
        var zwei = Pumpenplaner.Plane(Auftrag(leitungen: 2), Eben(1350));

        Assert.Equal((5967, 8), (b.Fuellmenge, b.Fuellminuten));

        // BRANDSchutz 6/2022 measured 13 minutes for this one.
        Assert.Equal((19000, 13), (a.Fuellmenge, a.Fuellminuten));
        Assert.Equal((18150, 8), (f.Fuellmenge, f.Fuellminuten));
        Assert.Equal((11934, 15), (zwei.Fuellmenge, zwei.Fuellminuten));
    }

    [Fact]
    public void The_water_of_a_metre_follows_from_the_inner_diameter()
    {
        static decimal Liter(int mm) => Math.Round((decimal)(Math.PI * mm * mm / 4000), 2);

        Assert.Equal(Liter(75), Foerdervorgaben.B.LiterJeMeter);
        Assert.Equal(Liter(110), Foerdervorgaben.A.LiterJeMeter);
        Assert.Equal(Liter(152), Foerdervorgaben.F.LiterJeMeter);
    }

    [Fact]
    public void An_f_line_counts_schlaeuche_of_50_metres()
    {
        var plan = Pumpenplaner.Plane(Auftrag(Foerdervorgaben.F, leitungen: 2, foerderstrom: 5000), Eben(1010));

        Assert.Equal((42, 4), (plan.Schlaeuche, plan.Reserveschlaeuche));
        Assert.Equal("42\u00A0F-Schläuche", Anzeige.Schlaeuche(plan.Schlaeuche, plan.Auftrag));
    }

    [Fact]
    public void A_pump_moved_back_recalculates_everything_after_it()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Eben(1200), [400]);

        Assert.Equal([0, 400, 941], plan.Standorte);
    }

    [Fact]
    public void Set_pumps_off_the_route_or_twice_in_one_place_are_left_out()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Eben(500), [0, 200, 200, 500, 900]);

        Assert.Equal([0, 200], plan.Standorte);
    }

    [Fact]
    public void A_pump_set_too_far_on_is_warned_of()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Eben(800), [700]);

        Assert.Contains(Foerderhinweise.Zu(plan), h => h.StartsWith("Hinter Pumpe 1 fällt der Druck", StringComparison.Ordinal));
    }

    // GUV-G 9102, 10.2.2: 16 bar for B, 12 for A and F. 10 m down are 1 bar, with no friction once the water stands.
    [Theory]
    [InlineData(Schlauchart.F, 10, 20, null)]
    [InlineData(Schlauchart.F, 10, 21, "12,1 bar, mehr als die 12 bar Arbeitsdruck eines F-Schlauchs")]
    [InlineData(Schlauchart.F, 8, 40, null)]
    [InlineData(Schlauchart.F, 8, 50, "13 bar, mehr als die 12 bar Arbeitsdruck eines F-Schlauchs")]
    [InlineData(Schlauchart.A, 10, 50, "15 bar, mehr als die 12 bar Arbeitsdruck eines A-Schlauchs")]
    [InlineData(Schlauchart.B, 10, 60, null)]
    [InlineData(Schlauchart.B, 10, 70, "17 bar, mehr als die 16 bar Arbeitsdruck eines B-Schlauchs")]
    public void Downhill_it_warns_of_more_than_the_schlauch_stands_once_the_water_stops(Schlauchart art, int druck, int gefaelle, string? text)
    {
        // The valley is half way: the pressure is highest there, not at the end.
        var auftrag = Auftrag(Foerdervorgaben.Von(art), foerderstrom: 1000, ausgangsdruck: druck);
        var plan = Pumpenplaner.Plane(auftrag, Hoehenprofil.Durch([(0, 500), (200, 500 - gefaelle), (400, 500)]));

        var hinweise = Foerderhinweise.Zu(plan).Where(h => h.StartsWith("Steht das Wasser", StringComparison.Ordinal)).ToList();
        var rechenweg = string.Join('\n', WasserfoerderungRechenweg.Zeilen(auftrag, plan));

        Assert.Equal(text is null ? 0 : 1, hinweise.Count);
        Assert.Equal(text is not null, rechenweg.Contains($"{druck} + {gefaelle}\u00A0m Gefälle ÷ 10 = ", StringComparison.Ordinal));
        if (text is not null)
        {
            Assert.Contains($"hinter Pumpe 1 auf bis zu {text} (DIN 14811:2008-01).", hinweise[0], StringComparison.Ordinal);
            Assert.DoesNotContain(Foerderhinweise.Zu(plan), h => h.StartsWith("Bergab steigt", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData(Schlauchart.A, 10, 1)]
    [InlineData(Schlauchart.A, 8, 0)]
    [InlineData(Schlauchart.B, 10, 0)]
    [InlineData(Schlauchart.F, 10, 0)]
    public void At_10_bar_it_warns_of_older_a_schlaeuche_tested_with_8(Schlauchart art, int druck, int hinweise)
    {
        var auftrag = Auftrag(Foerdervorgaben.Von(art), foerderstrom: 1000, ausgangsdruck: druck);

        Assert.Equal(hinweise, Foerderhinweise.ZumAuftrag(auftrag).Count(h => h.StartsWith("Ältere A-Schläuche (DIN 14811-1:1990) werden nur mit 8 bar geprüft.", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_cliff_no_pump_overcomes_ends_the_plan_and_says_where()
    {
        var plan = Pumpenplaner.Plane(Auftrag(), Hoehenprofil.Durch([(0, 400), (100, 400), (100.5, 480), (200, 480)]));

        Assert.Equal(100, plan.ZuSteilAb);
        Assert.Equal(200, plan.Abschnitte[^1].Bis);
        var hinweise = Foerderhinweise.Zu(plan);
        Assert.StartsWith("Ab 100\u00A0m ist die Strecke zu steil", hinweise[0], StringComparison.Ordinal);
        Assert.DoesNotContain(hinweise, h => h.StartsWith("Hinter Pumpe", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(800, 8, 0)]
    [InlineData(1000, 8, 1)]
    [InlineData(1000, 10, 0)]
    [InlineData(1200, 10, 2)]
    public void The_choices_alone_warn_of_a_pump_too_small_and_a_b_line_too_full(int foerderstrom, int druck, int hinweise)
    {
        Assert.Equal(hinweise, Foerderhinweise.ZumAuftrag(Auftrag(foerderstrom: foerderstrom, ausgangsdruck: druck)).Count);
    }

    [Fact]
    public void More_than_the_largest_pump_delivers_is_said()
    {
        var auftrag = Auftrag(Foerdervorgaben.F, foerderstrom: 4500, ausgangsdruck: 10m);

        Assert.Null(auftrag.Mindestpumpe);
        Assert.Contains("FPN 10-3000", Foerderhinweise.ZumAuftrag(auftrag)[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Only_for_f_it_says_that_the_length_of_a_schlauch_is_assumed()
    {
        static bool IstAnnahme(string h) => h.StartsWith("F-Schläuche sind mit angenommenen 50 m je Schlauch gezählt.", StringComparison.Ordinal);
        var f = Auftrag(Foerdervorgaben.F, foerderstrom: 1000, ausgangsdruck: 10m);

        Assert.Single(Foerderhinweise.ZumAuftrag(f), IstAnnahme);
        Assert.Single(Foerderhinweise.Zu(Pumpenplaner.Plane(f, Eben(1000))), IstAnnahme);
        Assert.Empty(Foerderhinweise.ZumAuftrag(Auftrag()));
        Assert.DoesNotContain(Foerderhinweise.ZumAuftrag(Auftrag(Foerdervorgaben.A, foerderstrom: 1000, ausgangsdruck: 10m)), h => h.Contains("angenommen", StringComparison.Ordinal));
    }

    [Fact]
    public void The_flows_on_offer_are_those_of_the_table_for_one_line_and_for_all()
    {
        Assert.Equal([600, 800, 1000, 1200], Foerdervorgaben.Foerderstroeme(Foerdervorgaben.B, 1));
        Assert.Equal([600, 800, 1000, 1200, 1600, 2000, 2400], Foerdervorgaben.Foerderstroeme(Foerdervorgaben.B, 2));
        Assert.Equal([1000, 2000, 2500, 3500, 4000, 4500], Foerdervorgaben.Foerderstroeme(Foerdervorgaben.F, 1));
        Assert.Equal([1000, 2000, 2500, 3500, 4000, 4500, 5000, 7000, 8000, 9000], Foerdervorgaben.Foerderstroeme(Foerdervorgaben.F, 2));
    }
}
