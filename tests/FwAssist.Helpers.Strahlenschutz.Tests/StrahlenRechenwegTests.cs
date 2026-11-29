namespace FwAssist.Helpers.Strahlenschutz.Tests;

public class StrahlenRechenwegTests
{
    [Fact]
    public void Without_a_tkz_the_steps_name_their_rule() =>
        Assert.Equal(
            [
                "In 1 m: TKZ × 10 µSv/h. 1 TKZ steht für 0,01 mSv/h in 1 m.",
                "In einem anderen Abstand: Dosisleistung in 1 m × (1 m ÷ Abstand)².",
                StrahlenRechenweg.Abstandsgesetz,
                StrahlenRechenweg.SichereSeite,
            ],
            StrahlenRechenweg.Tkz(null, 1m));

    [Fact]
    public void A_whole_calculation_shows_the_numbers_it_used() =>
        Assert.Equal(
            [
                "In 1 m: 2 × 10 µSv/h = 20 µSv/h.",
                "In 2 m: 20 µSv/h × (1 m ÷ 2 m)² = 5,0 µSv/h.",
                StrahlenRechenweg.Abstandsgesetz,
                StrahlenRechenweg.SichereSeite,
            ],
            StrahlenRechenweg.Tkz(2m, 2m));

    [Fact]
    public void A_distance_alone_takes_the_place_of_its_name() =>
        Assert.Equal(
            "In 2,5 m: Dosisleistung in 1 m × (1 m ÷ 2,5 m)².",
            StrahlenRechenweg.Tkz(null, 2.5m)[1]);

    [Fact]
    public void At_one_metre_there_is_no_second_step_only_its_rule() =>
        Assert.Equal(
            "In einem anderen Abstand: Dosisleistung in 1 m × (1 m ÷ Abstand)².",
            StrahlenRechenweg.Tkz(2m, 1m)[1]);

    [Fact]
    public void Without_a_valid_distance_the_second_step_shows_its_rule() =>
        Assert.Equal(
            "In einem anderen Abstand: Dosisleistung in 1 m × (1 m ÷ Abstand)².",
            StrahlenRechenweg.Tkz(2m, null)[1]);

    [Fact]
    public void A_tkz_of_zero_says_what_it_counts_as() =>
        Assert.Equal(
            "In 1 m: 0,05 × 10 µSv/h = 0,50 µSv/h. TKZ 0 zählt als 0,05.",
            StrahlenRechenweg.Tkz(0m, 1m)[0]);

    // 12,3 µSv/h is 13 at two significant figures, and the step to 2 m goes on from the 13.
    [Fact]
    public void A_step_that_was_rounded_says_so_and_the_next_goes_on_from_it() =>
        Assert.Equal(
            ["In 1 m: 1,23 × 10 µSv/h = 13 µSv/h, aufgerundet.", "In 2 m: 13 µSv/h × (1 m ÷ 2 m)² = 3,3 µSv/h, aufgerundet."],
            StrahlenRechenweg.Tkz(1.23m, 2m).Take(2));

    // 90 ÷ 9 is 10 exactly; the repeating third must not read as rounding.
    [Fact]
    public void Division_noise_is_not_called_rounding() =>
        Assert.Equal("In 3 m: 90 µSv/h × (1 m ÷ 3 m)² = 10 µSv/h.", StrahlenRechenweg.Tkz(9m, 3m)[1]);

    [Fact]
    public void A_high_dose_rate_reads_in_millisievert_as_the_result_does() =>
        Assert.Equal(
            ["In 1 m: 200 × 10 µSv/h = 2,0 mSv/h.", "In 2 m: 2,0 mSv/h × (1 m ÷ 2 m)² = 500 µSv/h."],
            StrahlenRechenweg.Tkz(200m, 2m).Take(2));

    [Theory]
    [InlineData(2, 2)]
    [InlineData(1.23, 2)]
    [InlineData(3.3, 3)]
    [InlineData(0, 0.5)]
    [InlineData(150, 7.5)]
    public void Every_result_is_the_end_of_its_step(double tkz, double abstand)
    {
        var zeilen = StrahlenRechenweg.Tkz((decimal)tkz, (decimal)abstand);

        Assert.Contains(
            $"= {StrahlenRechenweg.Dosis(StrahlenRechner.Tkz((decimal)tkz, 1m))}",
            zeilen[0],
            StringComparison.Ordinal);
        Assert.Contains(
            $"= {StrahlenRechenweg.Dosis(StrahlenRechner.Tkz((decimal)tkz, (decimal)abstand))}",
            zeilen[1],
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0.005, "unter 0,01 µSv/h")]
    [InlineData(0.012, "0,012 µSv/h")]
    [InlineData(5, "5,0 µSv/h")]
    [InlineData(20, "20 µSv/h")]
    [InlineData(1000, "1,0 mSv/h")]
    public void A_dose_rate_reads_with_two_significant_figures(double mikro, string text) =>
        Assert.Equal(text, StrahlenRechenweg.Dosis((decimal)mikro));
}
