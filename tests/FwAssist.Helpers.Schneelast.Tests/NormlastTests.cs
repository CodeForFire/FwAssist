using System.Globalization;

namespace FwAssist.Helpers.Schneelast.Tests;

public class NormlastTests
{
    private static decimal Dez(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    private static Schneelastzone Zone(string name) => Assert.IsType<Schneelastzone>(Schneelastzone.Finde(name));

    // Worked out apart from the code from the formulas of DIN EN 1991-1-3/NA. The norm's own figure
    // is not rounded down, so ours is never above it.
    [Theory]
    [InlineData("1", 0, "0.65")]
    [InlineData("1a", 0, "0.81")]
    [InlineData("2", 0, "0.85")]
    [InlineData("2a", 0, "1.06")]
    [InlineData("3", 0, "1.10")]
    [InlineData("1", 400, "0.65")]
    [InlineData("1", 500, "0.83")]
    [InlineData("1a", 500, "1.04")]
    [InlineData("2", 300, "0.89")]
    [InlineData("2", 400, "1.21")]
    [InlineData("2", 500, "1.60")]
    [InlineData("2a", 400, "1.51")]
    [InlineData("3", 300, "1.28")]
    [InlineData("3", 620, "3.22")]
    [InlineData("3", 1500, "13.86")]
    public void The_load_on_the_ground_follows_zone_and_height(string zone, int hoehe, string boden) =>
        Assert.Equal(Dez(boden), Normlast.Rechne(Zone(zone), hoehe, 0m).Boden);

    [Theory]
    [InlineData(0, "0.80")]
    [InlineData(30, "0.80")]
    [InlineData(31, "0.77")]
    [InlineData(45, "0.40")]
    [InlineData(59, "0.02")]
    [InlineData(60, "0")]
    [InlineData(70, "0")]
    public void The_share_on_the_roof_falls_from_30_to_60_degrees(int neigung, string beiwert) =>
        Assert.Equal(Dez(beiwert), Normlast.Beiwert(neigung));

    [Fact]
    public void The_load_on_the_roof_rounds_down()
    {
        // 0,8 × 1,21 is 0,968.
        var last = Normlast.Rechne(Zone("2"), 400m, 25m);

        Assert.Equal(new Normlast(1.21m, 0.8m, 0.96m), last);
        Assert.Equal(96m, last.Kg);
    }

    [Fact]
    public void The_zones_are_those_of_the_dibts_list()
    {
        Assert.Equal(["1", "1a", "2", "2a", "3"], Schneelastzone.Alle.Select(z => z.Name));
        Assert.Null(Schneelastzone.Finde("3a"));
        Assert.Null(Schneelastzone.Finde(null));
    }

    [Fact]
    public void The_estimate_is_worked_through_step_by_step() =>
        Assert.Equal(
            [
                "Auf dem Boden, Zone 2: 0,25 + 1,91 × ((450 + 140) / 760)² = 1,40 kN/m².",
                "Formbeiwert bis 30° Dachneigung: 0,80.",
                "Auf dem Dach: 1,40 × 0,80 = 1,12 kN/m² = 112 kg/m².",
                NormlastRechenweg.SichereSeite,
            ],
            NormlastRechenweg.Schritte(Zone("2"), 450m, 20m));

    [Fact]
    public void A_raised_zone_its_least_load_and_a_steep_roof_are_explained() =>
        Assert.Equal(
            [
                "Auf dem Boden, Zone 1a: 1,25 × (0,19 + 0,91 × ((100 + 140) / 760)²) = 0,35 kN/m², aber mindestens 0,81 kN/m².",
                "Formbeiwert über 30° Dachneigung: 0,80 × (60 − 45) / 30 = 0,40.",
                "Auf dem Dach: 0,81 × 0,40 = 0,32 kN/m² = 32 kg/m².",
                NormlastRechenweg.SichereSeite,
            ],
            NormlastRechenweg.Schritte(Zone("1a"), 100m, 45m));

    [Theory]
    [InlineData(60)]
    [InlineData(70)]
    public void A_roof_too_steep_for_an_estimate_shows_none_in_the_steps(int neigung)
    {
        var schritte = NormlastRechenweg.Schritte(Zone("2"), 450m, neigung);

        Assert.Equal(NormlastRechenweg.OhneSchaetzung, schritte[2]);
        Assert.DoesNotContain(schritte, s => s.Contains("kg/m²", StringComparison.Ordinal));
    }

    [Fact]
    public void Before_anything_is_entered_the_rule_stands_there()
    {
        Assert.Equal(
            [
                "Auf dem Boden, in kN/m²: aus Zone und Höhe über dem Meer, je Zone mit einem Mindestwert.",
                "Formbeiwert bis 30° Dachneigung: 0,80, darüber 0,80 × (60 − Dachneigung) / 30.",
                "Auf dem Dach: Last auf dem Boden × Formbeiwert.",
                NormlastRechenweg.SichereSeite,
            ],
            NormlastRechenweg.Schritte(null, null, null));
        Assert.Equal(
            "Auf dem Boden, Zone 3: 0,31 + 2,91 × ((Höhe + 140) / 760)², mindestens 1,10 kN/m².",
            NormlastRechenweg.Schritte(Zone("3"), null, 20m)[0]);
    }

    [Fact]
    public void The_zone_tab_names_the_norm_of_each_baujahr_and_who_to_ask()
    {
        Assert.Equal(["WAS DAS DACH WIRKLICH TRÄGT", "NORM NACH BAUJAHR"], Schneelastinhalte.Zone.Select(a => a.Titel));
        Assert.All(Schneelastinhalte.Zone, a => Assert.StartsWith("Quelle: ", a.Quelle, StringComparison.Ordinal));
        Assert.Contains(Schneelastinhalte.Zone[0].Zeilen, z => z.Text.Contains("Statiker", StringComparison.Ordinal));
        Assert.Equal(4, Schneelastinhalte.Zone[1].Zeilen.Count);
    }
}
