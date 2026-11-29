using FwAssist.Core;

namespace FwAssist.Helpers.Schaummittel.Tests;

public class SchaumRechenwegTests
{
    [Fact]
    public void Without_values_every_vorrat_step_names_its_rule() =>
        Assert.Equal(
            [
                "Gemisch aus dem Schaummittel: Schaummittel ÷ Zumischrate, abgerundet auf ganze Liter.",
                "Gemisch aus dem Wasser: Wasser ÷ (100 % − Zumischrate), abgerundet auf ganze Liter. "
                    + "Ohne Wasservorrat unbegrenzt.",
                "Schaum: Gemisch × Verschäumungszahl ÷ 1.000 l/m³, abgerundet auf 0,1 m³.",
                "Schaummittel: Gemisch × Zumischrate, aufgerundet auf ganze Liter.",
                "Wasser: Gemisch × (100 % − Zumischrate), aufgerundet auf ganze Liter.",
                SchaumRechenweg.SichereSeite,
            ],
            SchaumRechenweg.Vorrat(null, null, null, null));

    [Fact]
    public void A_whole_vorrat_shows_the_numbers_it_used_and_what_was_rounded() =>
        Assert.Equal(
            [
                "Gemisch aus dem Schaummittel: 200 l ÷ 3 % = 6.666 l, abgerundet.",
                "Gemisch aus dem Wasser: Wasser ÷ 97 %, abgerundet auf ganze Liter. Ohne Wasservorrat unbegrenzt.",
                "Schaum: 6.666 l × 10 ÷ 1.000 l/m³ = 66,6 m³, abgerundet.",
                "Schaummittel: 6.666 l × 3 % = 200 l, aufgerundet.",
                "Wasser: 6.666 l × 97 % = 6.467 l, aufgerundet.",
                SchaumRechenweg.SichereSeite,
            ],
            SchaumRechenweg.Vorrat(200m, null, 3m, 10m));

    [Fact]
    public void A_small_tank_shows_both_gemische_and_the_steps_go_on_from_the_smaller() =>
        Assert.Equal(
            [
                "Gemisch aus dem Schaummittel: 100 l ÷ 3 % = 3.333 l, abgerundet.",
                "Gemisch aus dem Wasser: 970 l ÷ 97 % = 1.000 l. Der kleinere Wert zählt.",
                "Schaum: 1.000 l × 10 ÷ 1.000 l/m³ = 10,0 m³.",
                "Schaummittel: 1.000 l × 3 % = 30 l.",
                "Wasser: 1.000 l × 97 % = 970 l.",
                SchaumRechenweg.SichereSeite,
            ],
            SchaumRechenweg.Vorrat(100m, 970m, 3m, 10m));

    [Fact]
    public void A_value_entered_takes_the_place_of_its_name() =>
        Assert.Equal(
            [
                "Gemisch aus dem Schaummittel: 0,5 l ÷ Zumischrate, abgerundet auf ganze Liter.",
                "Gemisch aus dem Wasser: 1.000 l ÷ (100 % − Zumischrate), abgerundet auf ganze Liter. "
                    + "Der kleinere Wert zählt.",
                "Schaum: Gemisch × 75 ÷ 1.000 l/m³, abgerundet auf 0,1 m³.",
                "Schaummittel: Gemisch × Zumischrate, aufgerundet auf ganze Liter.",
                "Wasser: Gemisch × (100 % − Zumischrate), aufgerundet auf ganze Liter.",
                SchaumRechenweg.SichereSeite,
            ],
            SchaumRechenweg.Vorrat(0.5m, 1000m, null, 75m));

    [Fact]
    public void A_zumischrate_alone_fills_in_both_shares() =>
        Assert.Equal(
            "Wasser: Gemisch × 99,5 %, aufgerundet auf ganze Liter.",
            SchaumRechenweg.Vorrat(null, null, 0.5m, null)[4]);

    [Fact]
    public void Without_values_every_raum_step_names_its_rule() =>
        Assert.Equal(
            [
                "Raum: Länge × Breite × Höhe, aufgerundet auf 0,1 m³.",
                "Schaum: Raum × (100 % + Zuschlag), aufgerundet auf 0,1 m³.",
                "Gemisch: Schaum × 1.000 l/m³ ÷ Verschäumungszahl, aufgerundet auf ganze Liter.",
                "Schaummittel: Gemisch × Zumischrate, aufgerundet auf ganze Liter.",
                "Wasser: Gemisch × (100 % − Zumischrate), aufgerundet auf ganze Liter.",
                SchaumRechenweg.SichereSeite,
            ],
            SchaumRechenweg.Raum(null, null, null, null, null, null));

    [Fact]
    public void A_whole_raum_shows_the_numbers_it_used() =>
        Assert.Equal(
            [
                "Raum: 10 m × 5 m × 3 m = 150,0 m³.",
                "Schaum: 150,0 m³ × (100 % + 0 % Zuschlag) = 150,0 m³.",
                "Gemisch: 150,0 m³ × 1.000 l/m³ ÷ 10 = 15.000 l.",
                "Schaummittel: 15.000 l × 3 % = 450 l.",
                "Wasser: 15.000 l × 97 % = 14.550 l.",
                SchaumRechenweg.SichereSeite,
            ],
            SchaumRechenweg.Raum(10m, 5m, 3m, 0m, 3m, 10m));

    // 1,01 m³ is 1,1 m³; × 110 % = 1,21, so 1,3 m³; × 1.000 ÷ 75 = 17,3 l, so 18 l.
    [Fact]
    public void Each_raum_step_goes_on_from_the_rounded_figure_before_it() =>
        Assert.Equal(
            [
                "Raum: 1,01 m × 1 m × 1 m = 1,1 m³, aufgerundet.",
                "Schaum: 1,1 m³ × (100 % + 10 % Zuschlag) = 1,3 m³, aufgerundet.",
                "Gemisch: 1,3 m³ × 1.000 l/m³ ÷ 75 = 18 l, aufgerundet.",
                "Schaummittel: 18 l × 3 % = 1 l, aufgerundet.",
                "Wasser: 18 l × 97 % = 18 l, aufgerundet.",
                SchaumRechenweg.SichereSeite,
            ],
            SchaumRechenweg.Raum(1.01m, 1m, 1m, 10m, 3m, 75m));

    [Fact]
    public void A_zuschlag_that_comes_out_even_is_not_called_rounded() =>
        Assert.Equal(
            "Schaum: 150,0 m³ × (100 % + 10 % Zuschlag) = 165,0 m³.",
            SchaumRechenweg.Raum(10m, 5m, 3m, 10m, 3m, 10m)[1]);

    [Fact]
    public void A_raum_with_a_missing_side_keeps_the_others() =>
        Assert.Equal(
            ["Raum: 10 m × Breite × 2,5 m, aufgerundet auf 0,1 m³.", "Schaum: Raum × (100 % + 20 % Zuschlag), aufgerundet auf 0,1 m³."],
            SchaumRechenweg.Raum(10m, null, 2.5m, 20m, null, null).Take(2));

    [Theory]
    [InlineData(200, null, 3, 10)]
    [InlineData(100, 970, 3, 10)]
    [InlineData(7, 50, 0.5, 500)]
    [InlineData(1, null, 3, 1)]
    public void Every_vorrat_result_is_the_end_of_a_step(int schaummittel, int? wasser, double zumisch, int zahl)
    {
        var rate = (decimal)zumisch;
        var ergebnis = SchaumRechner.Vorrat(schaummittel, wasser, rate, zahl);
        var zeilen = SchaumRechenweg.Vorrat(schaummittel, wasser, rate, zahl);

        Assert.Contains($"= {Kubik(ergebnis.SchaumKubikmeter)}", zeilen[2], StringComparison.Ordinal);
        Assert.StartsWith($"Schaum: {Liter(ergebnis.GemischLiter)} ", zeilen[2], StringComparison.Ordinal);
        Assert.Contains($"= {Liter(ergebnis.SchaummittelLiter)}", zeilen[3], StringComparison.Ordinal);
        Assert.Contains($"= {Liter(ergebnis.WasserLiter)}", zeilen[4], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(10, 5, 3, 0, 3, 10)]
    [InlineData(1.01, 1, 1, 10, 3, 75)]
    [InlineData(12.5, 7.3, 2.8, 25, 1, 500)]
    public void Every_raum_result_is_the_end_of_a_step(
        double laenge, double breite, double hoehe, int zuschlag, int zumisch, int zahl)
    {
        var ergebnis = SchaumRechner.Raum((decimal)laenge, (decimal)breite, (decimal)hoehe, zuschlag, zumisch, zahl);
        var zeilen = SchaumRechenweg.Raum((decimal)laenge, (decimal)breite, (decimal)hoehe, zuschlag, zumisch, zahl);

        Assert.Contains($"= {Kubik(ergebnis.VolumenKubikmeter)}", zeilen[0], StringComparison.Ordinal);
        Assert.Contains($"= {Kubik(ergebnis.SchaumKubikmeter)}", zeilen[1], StringComparison.Ordinal);
        Assert.Contains($"= {Liter(ergebnis.GemischLiter)}", zeilen[2], StringComparison.Ordinal);
        Assert.Contains($"= {Liter(ergebnis.SchaummittelLiter)}", zeilen[3], StringComparison.Ordinal);
        Assert.Contains($"= {Liter(ergebnis.WasserLiter)}", zeilen[4], StringComparison.Ordinal);
    }

    private static string Kubik(decimal value) => $"{Formatting.Number(value, 1)} m³";

    private static string Liter(decimal value) => $"{Formatting.Number(value, 0)} l";
}
