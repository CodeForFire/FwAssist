namespace FwAssist.Helpers.Baustoffe.Tests;

public class HolzRechnerTests
{
    [Theory]
    [InlineData(Holzart.Vollholz, "0.8")]
    [InlineData(Holzart.Brettschichtholz, "0.7")]
    [InlineData(Holzart.Laubholz, "0.55")]
    public void Each_wood_burns_at_its_rate_for_several_sides_from_table_3_1(Holzart holz, string rate) =>
        Assert.Equal(decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture), HolzRechner.Abbrandrate(holz));

    [Fact]
    public void An_unknown_wood_is_refused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => HolzRechner.Abbrandrate((Holzart)99));

    [Fact]
    public void A_beam_of_14_by_24_cm_after_30_minutes_keeps_7_8_by_20_9_cm()
    {
        var e = HolzRechner.Rechne(Holzart.Vollholz, Brandseiten.UntenUndSeiten, 14m, 24m, 30m);

        Assert.Equal(0.8m, e.AbbrandrateMmJeMinute);
        Assert.Equal(24m, e.AbbrandMm);
        Assert.Equal(7m, e.DurchwaermtMm);
        Assert.Equal(31m, e.WirksamMm);
        Assert.Equal(7.8m, e.RestBreiteCm);
        Assert.Equal(20.9m, e.RestHoeheCm);
        Assert.Equal(336m, e.AusgangsflaecheQcm);
        Assert.Equal(163m, e.RestflaecheQcm);
        Assert.Equal(48m, e.RestflaecheProzent);
        Assert.Equal(new HolzBiegung(8064m, 3407m, 42m), e.Biegung);
        Assert.False(e.IstDurchgebrannt);
    }

    [Fact]
    public void Brettschichtholz_and_laubholz_burn_slower()
    {
        Assert.Equal(28m, HolzRechner.Rechne(Holzart.Brettschichtholz, Brandseiten.UntenUndSeiten, 14m, 24m, 30m).WirksamMm);
        var eiche = HolzRechner.Rechne(Holzart.Laubholz, Brandseiten.UntenUndSeiten, 14m, 24m, 30m);
        Assert.Equal(17m, eiche.AbbrandMm);
        Assert.Equal(24m, eiche.WirksamMm);
    }

    [Theory]
    [InlineData(10, "3.5", 8, 12)]
    [InlineData(13, "4.55", 11, 16)]
    [InlineData(19, "6.65", 16, 23)]
    [InlineData(20, "7", 16, 23)]
    [InlineData(60, "7", 48, 55)]
    public void The_heated_layer_counts_in_full_from_20_minutes_and_in_part_before(int minuten, string schicht, int abbrand, int wirksam)
    {
        var e = HolzRechner.Rechne(Holzart.Vollholz, Brandseiten.UntenUndSeiten, 40m, 40m, minuten);

        Assert.Equal(decimal.Parse(schicht, System.Globalization.CultureInfo.InvariantCulture), e.DurchwaermtMm);
        Assert.Equal(abbrand, e.AbbrandMm);
        Assert.Equal(wirksam, e.WirksamMm);
    }

    [Fact]
    public void A_column_burns_from_all_four_sides_and_gets_no_bending_figure()
    {
        var e = HolzRechner.Rechne(Holzart.Vollholz, Brandseiten.AlleSeiten, 20m, 20m, 30m);

        Assert.Equal(13.8m, e.RestBreiteCm);
        Assert.Equal(13.8m, e.RestHoeheCm);
        Assert.Equal(190m, e.RestflaecheQcm);
        Assert.Equal(400m, e.AusgangsflaecheQcm);
        Assert.Equal(47m, e.RestflaecheProzent);
        Assert.Null(e.Biegung);
    }

    [Fact]
    public void A_slab_burns_from_below_only_and_keeps_its_width()
    {
        var e = HolzRechner.Rechne(Holzart.Vollholz, Brandseiten.EineSeite, 14m, 24m, 30m);

        Assert.Equal(14m, e.RestBreiteCm);
        Assert.Equal(20.9m, e.RestHoeheCm);
        Assert.Equal(292m, e.RestflaecheQcm);
        Assert.Equal(86m, e.RestflaecheProzent);
        Assert.Equal(new HolzBiegung(8064m, 6115m, 75m), e.Biegung);
    }

    [Theory]
    [InlineData(6.2, 24)]
    [InlineData(6, 24)]
    [InlineData(14, 3.1)]
    [InlineData(14, 2)]
    public void A_member_burnt_through_keeps_nothing_and_never_a_negative_size(double breite, double hoehe)
    {
        var e = HolzRechner.Rechne(Holzart.Vollholz, Brandseiten.UntenUndSeiten, (decimal)breite, (decimal)hoehe, 30m);

        Assert.True(e.IstDurchgebrannt);
        Assert.Equal(0m, e.RestBreiteCm);
        Assert.Equal(0m, e.RestHoeheCm);
        Assert.Equal(0m, e.RestflaecheQcm);
        Assert.Equal(0m, e.RestflaecheProzent);
        Assert.Equal(0m, e.Biegung?.Rest);
        Assert.Equal(0m, e.Biegung?.Prozent);
    }

    [Fact]
    public void What_is_left_rounds_down_and_what_was_there_rounds_up()
    {
        // 14,05 × 24,05 = 337,9025: the whole rounds up to 338, so the share errs low.
        var e = HolzRechner.Rechne(Holzart.Vollholz, Brandseiten.UntenUndSeiten, 14.05m, 24.05m, 30m);

        Assert.Equal(7.8m, e.RestBreiteCm);
        Assert.Equal(20.9m, e.RestHoeheCm);
        Assert.Equal(338m, e.AusgangsflaecheQcm);
        Assert.Equal(163m, e.RestflaecheQcm);
        Assert.Equal(48m, e.RestflaecheProzent);
        Assert.Equal(8127m, e.Biegung?.Ausgang);
    }

    [Fact]
    public void A_depth_that_lands_on_a_whole_millimetre_is_not_rounded_up_further()
    {
        Assert.Equal(24m, HolzRechner.AbbrandMm(0.8m, 30m));
        Assert.Equal(25m, HolzRechner.AbbrandMm(0.8m, 30.1m));
        Assert.Equal(31m, HolzRechner.WirksamMm(24m, 7m));
    }

    // A value typed with many decimals keeps them: a depth still rounds up, a rest still down.
    [Fact]
    public void A_fraction_beyond_six_places_still_rounds_to_the_safe_side()
    {
        Assert.Equal(25m, HolzRechner.AbbrandMm(0.8m, 30.0000001m));

        var e = HolzRechner.Rechne(Holzart.Vollholz, Brandseiten.UntenUndSeiten, 14.09999999m, 24m, 30m);
        Assert.Equal(7.8m, e.RestBreiteCm);
        Assert.Equal(20.9m, HolzRechner.RestCm(24.09999999m, 1, 31m));
    }

    [Fact]
    public void A_share_rounds_down_to_whole_per_cent()
    {
        Assert.Equal(49m, HolzRechner.Prozent(99m, 200m));
        Assert.Equal(50m, HolzRechner.Prozent(100m, 200m));
    }

    [Theory]
    [InlineData(Brandseiten.UntenUndSeiten, 2, 1, true)]
    [InlineData(Brandseiten.AlleSeiten, 2, 2, false)]
    [InlineData(Brandseiten.EineSeite, 0, 1, true)]
    public void The_sides_in_the_fire_decide_what_burns_away(Brandseiten seiten, int breite, int hoehe, bool biegung)
    {
        Assert.Equal(breite, HolzRechner.SeitenInDerBreite(seiten));
        Assert.Equal(hoehe, HolzRechner.SeitenInDerHoehe(seiten));
        Assert.Equal(biegung, HolzRechner.HatBiegewiderstand(seiten));
    }
}
