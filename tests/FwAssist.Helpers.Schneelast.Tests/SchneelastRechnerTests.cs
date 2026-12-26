using System.Globalization;

namespace FwAssist.Helpers.Schneelast.Tests;

public class SchneelastRechnerTests
{
    // The table on page 4 of the Bavarian Merkblatt, every angle of it.
    [Theory]
    [InlineData(0, "1.00")]
    [InlineData(10, "1.02")]
    [InlineData(20, "1.07")]
    [InlineData(25, "1.11")]
    [InlineData(30, "1.16")]
    [InlineData(35, "1.23")]
    [InlineData(40, "1.31")]
    [InlineData(45, "1.42")]
    [InlineData(50, "1.56")]
    [InlineData(55, "1.75")]
    [InlineData(60, "2.00")]
    public void The_correction_for_the_pitch_is_the_merkblatts_table(int neigung, string faktor) =>
        Assert.Equal(decimal.Parse(faktor, CultureInfo.InvariantCulture), SchneelastRechner.Neigungsfaktor(neigung));

    [Fact]
    public void The_samples_of_the_issue_come_to_their_mean_and_their_heaviest()
    {
        var ergebnis = SchneelastRechner.Rechne([0.62m, 0.70m, 0.81m], 10m, 1m, 20m);

        Assert.Equal(78.5m, ergebnis.OeffnungQcm);
        Assert.Equal(1.07m, ergebnis.Faktor);
        Assert.Equal(new Dachlast(0.71m, 91m, 100m, 107m), ergebnis.Mittel);
        Assert.Equal(new Dachlast(0.81m, 104m, 113m, 121m), ergebnis.Schwerste);
        Assert.Equal(1.07m, ergebnis.Mittel.Kilonewton);
        Assert.Equal(1.21m, ergebnis.Schwerste.Kilonewton);
    }

    // Page 4 of the Merkblatt gives 255 kg/m² for 2 kg on a flat roof, and 1,05 kN/m² for 0,67 kg at
    // 35°. Rounded to the safe side, ours are never below them and at most 2 kg above.
    [Theory]
    [InlineData("2", 0, 255)]
    [InlineData("0.67", 35, 105)]
    public void The_merkblatts_examples_are_met_and_never_undercut(string probe, int neigung, int merkblatt)
    {
        var last = SchneelastRechner.Rechne([decimal.Parse(probe, CultureInfo.InvariantCulture)], 10m, 0m, neigung).Mittel.JeGrundriss;

        Assert.InRange(last, merkblatt, merkblatt + 2);
    }

    [Fact]
    public void The_opening_rounds_down_and_every_load_up()
    {
        // π × 10² / 4 is 78,539…
        Assert.Equal(78.5m, SchneelastRechner.OeffnungQcm(10m));

        // 0,5 kg on 78,5 cm² is 63,69… kg/m².
        Assert.Equal(64m, SchneelastRechner.JeDachflaeche(0.5m, 78.5m));
        Assert.Equal(5m, SchneelastRechner.EisLast(0.5m));
        Assert.Equal(69m, SchneelastRechner.JeGrundriss(64m, 1.07m));
        Assert.Equal(0.667m, SchneelastRechner.MittelKg([0.5m, 0.7m, 0.8m]));
        Assert.Equal(5386m, SchneelastRechner.GesamtKg(107m, 50.33m));
        Assert.Equal(25.7m, SchneelastRechner.Tonnen(25680m));
        Assert.Equal(72m, SchneelastRechner.AnteilProzent(1.07m, 1.5m));
    }

    [Fact]
    public void An_exact_step_is_not_rounded_any_further()
    {
        Assert.Equal(100m, SchneelastRechner.JeDachflaeche(0.785m, 78.5m));
        Assert.Equal(9m, SchneelastRechner.EisLast(1m));
        Assert.Equal(107m, SchneelastRechner.JeGrundriss(100m, 1.07m));
        Assert.Equal(0.7m, SchneelastRechner.MittelKg([0.6m, 0.7m, 0.8m]));
        Assert.Equal(25m, SchneelastRechner.Tonnen(25000m));
        Assert.Equal(100m, SchneelastRechner.AnteilProzent(1.5m, 1.5m));
    }

    [Fact]
    public void Equal_samples_finer_than_a_gram_have_the_same_mean_and_heaviest()
    {
        var ergebnis = SchneelastRechner.Rechne([0.0117m, 0.0117m], 5m, 0m, 0m);

        Assert.Equal(0.012m, ergebnis.Schwerste.ProbeKg);
        Assert.Equal(ergebnis.Mittel, ergebnis.Schwerste);
    }

    [Fact]
    public void A_load_above_the_statik_is_more_than_100_per_cent() =>
        Assert.Equal(126m, SchneelastRechner.AnteilProzent(1.07m, 0.85m));

    [Fact]
    public void Without_a_sample_a_pipe_or_a_pitch_there_is_no_result()
    {
        var alles = new SchneelastEingabe([0.7m], 10m, null, 0m);

        Assert.NotNull(alles.Rechne());
        Assert.Null((alles with { ProbenKg = [] }).Rechne());
        Assert.Null((alles with { DurchmesserCm = null }).Rechne());
        Assert.Null((alles with { NeigungGrad = null }).Rechne());
    }

    [Fact]
    public void No_ice_entered_counts_as_none()
    {
        var last = new SchneelastEingabe([0.785m], 10m, null, 0m).Rechne()?.Mittel;

        Assert.Equal(new Dachlast(0.785m, 100m, 100m, 100m), last);
    }
}
