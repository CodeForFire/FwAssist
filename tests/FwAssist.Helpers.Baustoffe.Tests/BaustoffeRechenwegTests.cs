namespace FwAssist.Helpers.Baustoffe.Tests;

public class BaustoffeRechenwegTests
{
    [Fact]
    public void A_beam_is_worked_through_from_the_rate_to_the_rest_biegewiderstand()
    {
        Assert.Equal(
            [
                "Abbrandrate für Vollholz aus Nadelholz: 0,8 mm/min, der Wert für Brand von mehreren Seiten.",
                "Abbrand: 0,8 mm/min × 30 min = 24 mm = 2,4 cm.",
                "Dazu 7 mm für die durchwärmte Schicht, die nicht mehr trägt: 24 mm + 7 mm = 31 mm = 3,1 cm.",
                "Breite, Brand von beiden Seiten: 14 cm − 2 × 3,1 cm = 7,8 cm.",
                "Höhe, Brand nur von unten: 24 cm − 3,1 cm = 20,9 cm.",
                "Restfläche: 7,8 cm × 20,9 cm = 163 cm², von 336 cm² sind das 48 %.",
                "Rest-Biegewiderstand, Breite × Höhe²: 7,8 × 20,9² = 3.407, von 14 × 24² = 8.064 sind das 42 %.",
                BaustoffeRechenweg.Brenndauer,
                BaustoffeRechenweg.SichereSeite,
            ],
            BaustoffeRechenweg.Holz(Holzart.Vollholz, Brandseiten.UntenUndSeiten, 14m, 24m, 30m));
    }

    [Fact]
    public void Before_anything_is_typed_the_names_stand_in_for_the_values()
    {
        Assert.Equal(
            [
                "Abbrandrate für Brettschichtholz aus Nadelholz: 0,7 mm/min, der Wert für Brand von mehreren Seiten.",
                "Abbrand: 0,7 mm/min × Brenndauer.",
                "Dazu 7 mm für die durchwärmte Schicht, die nicht mehr trägt, unter 20 min anteilig.",
                "Breite, Brand von beiden Seiten: Breite − 2 × Tiefe.",
                "Höhe, Brand nur von unten: Höhe − Tiefe.",
                "Restfläche: Rest der Breite × Rest der Höhe, im Verhältnis zu Breite × Höhe.",
                "Rest-Biegewiderstand, Breite × Höhe²: Rest der Breite × Rest der Höhe², im Verhältnis zu Breite × Höhe².",
                BaustoffeRechenweg.Brenndauer,
                BaustoffeRechenweg.SichereSeite,
            ],
            BaustoffeRechenweg.Holz(Holzart.Brettschichtholz, Brandseiten.UntenUndSeiten, null, null, null));
    }

    [Fact]
    public void A_time_alone_already_gives_the_depths_and_the_sizes_still_wait()
    {
        var lines = BaustoffeRechenweg.Holz(Holzart.Vollholz, Brandseiten.UntenUndSeiten, 14m, null, 30m);

        Assert.Equal("Breite, Brand von beiden Seiten: 14 cm − 2 × 3,1 cm.", lines[3]);
        Assert.Equal("Höhe, Brand nur von unten: Höhe − 3,1 cm.", lines[4]);
        Assert.Equal("Restfläche: Rest der Breite × Rest der Höhe, im Verhältnis zu 14 cm × Höhe.", lines[5]);
        Assert.Equal("Rest-Biegewiderstand, Breite × Höhe²: Rest der Breite × Rest der Höhe², im Verhältnis zu 14 × Höhe².", lines[6]);
    }

    [Fact]
    public void Under_20_minutes_the_heated_layer_is_scaled_and_each_depth_is_rounded_up()
    {
        var lines = BaustoffeRechenweg.Holz(Holzart.Vollholz, Brandseiten.UntenUndSeiten, 14m, 24m, 13m);

        Assert.Equal("Abbrand: 0,8 mm/min × 13 min = 10,4 mm, aufgerundet 11 mm = 1,1 cm.", lines[1]);
        Assert.Equal(
            "Dazu die durchwärmte Schicht, die nicht mehr trägt, unter 20 min anteilig: 7 mm × 13/20 = 4,55 mm. 11 mm + 4,55 mm = 15,55 mm, aufgerundet 16 mm = 1,6 cm.",
            lines[2]);
    }

    [Fact]
    public void At_20_minutes_the_heated_layer_counts_in_full()
    {
        var lines = BaustoffeRechenweg.Holz(Holzart.Vollholz, Brandseiten.UntenUndSeiten, 14m, 24m, 20m);

        Assert.Equal("Dazu 7 mm für die durchwärmte Schicht, die nicht mehr trägt: 16 mm + 7 mm = 23 mm = 2,3 cm.", lines[2]);
    }

    [Fact]
    public void Laubholz_shows_its_rate_with_two_decimals() =>
        Assert.StartsWith(
            "Abbrandrate für Laubholz wie Eiche: 0,55 mm/min",
            BaustoffeRechenweg.Holz(Holzart.Laubholz, Brandseiten.UntenUndSeiten, null, null, null)[0],
            StringComparison.Ordinal);

    [Fact]
    public void A_column_burns_from_above_too_and_says_why_it_has_no_bending_figure()
    {
        var lines = BaustoffeRechenweg.Holz(Holzart.Vollholz, Brandseiten.AlleSeiten, 20m, 20m, 30m);

        Assert.Equal("Breite, Brand von beiden Seiten: 20 cm − 2 × 3,1 cm = 13,8 cm.", lines[3]);
        Assert.Equal("Höhe, Brand von oben und unten: 20 cm − 2 × 3,1 cm = 13,8 cm.", lines[4]);
        Assert.Equal("Restfläche: 13,8 cm × 13,8 cm = 190 cm², von 400 cm² sind das 47 %.", lines[5]);
        Assert.StartsWith("Rest-Biegewiderstand: für eine Stütze kein Wert.", lines[6], StringComparison.Ordinal);
    }

    [Fact]
    public void A_slab_keeps_its_width()
    {
        var lines = BaustoffeRechenweg.Holz(Holzart.Vollholz, Brandseiten.EineSeite, 14m, 24m, 30m);

        Assert.Equal("Breite, kein Brand von der Seite: 14 cm = 14,0 cm.", lines[3]);
        Assert.Equal("Höhe, Brand nur von unten: 24 cm − 3,1 cm = 20,9 cm.", lines[4]);
    }

    [Fact]
    public void A_slab_shows_its_width_rounded_down_as_the_result_does()
    {
        Assert.Equal(
            "Breite, kein Brand von der Seite: 14,05 cm = 14,0 cm.",
            BaustoffeRechenweg.Holz(Holzart.Vollholz, Brandseiten.EineSeite, 14.05m, 24m, 30m)[3]);
        Assert.Equal(
            "Breite, kein Brand von der Seite: 14 cm: Es bleibt kein tragendes Holz.",
            BaustoffeRechenweg.Holz(Holzart.Vollholz, Brandseiten.EineSeite, 14m, 2m, 30m)[3]);
        Assert.Equal(
            "Breite, kein Brand von der Seite: Breite.",
            BaustoffeRechenweg.Holz(Holzart.Vollholz, Brandseiten.EineSeite, null, 24m, 30m)[3]);
    }

    [Fact]
    public void A_member_burnt_through_says_so_and_ends_at_nothing()
    {
        var lines = BaustoffeRechenweg.Holz(Holzart.Vollholz, Brandseiten.UntenUndSeiten, 6m, 24m, 30m);

        Assert.Equal("Breite, Brand von beiden Seiten: 6 cm − 2 × 3,1 cm: Es bleibt kein tragendes Holz.", lines[3]);
        Assert.Equal("Höhe, Brand nur von unten: 24 cm − 3,1 cm: Es bleibt kein tragendes Holz.", lines[4]);
        Assert.Equal("Restfläche: 0 cm², von 144 cm² sind das 0 %.", lines[5]);
        Assert.Equal("Rest-Biegewiderstand: 0, von 3.456 sind das 0 %.", lines[6]);
        Assert.DoesNotContain(lines, l => l.Contains("−0", StringComparison.Ordinal) || l.Contains("= -", StringComparison.Ordinal));
    }

    // Every figure the screen shows can be found in the explanation (#103).
    [Theory]
    [InlineData(Brandseiten.UntenUndSeiten, 13)]
    [InlineData(Brandseiten.UntenUndSeiten, 30)]
    [InlineData(Brandseiten.AlleSeiten, 45)]
    [InlineData(Brandseiten.EineSeite, 90)]
    public void Every_result_appears_in_the_explanation(Brandseiten seiten, int minuten)
    {
        var e = HolzRechner.Rechne(Holzart.Vollholz, seiten, 16m, 28m, minuten);
        var text = string.Join("\n", BaustoffeRechenweg.Holz(Holzart.Vollholz, seiten, 16m, 28m, minuten));

        Assert.Contains($"= {BaustoffeRechenweg.Cm(e.AbbrandMm)}", text, StringComparison.Ordinal);
        Assert.Contains($"= {BaustoffeRechenweg.Cm(e.WirksamMm)}", text, StringComparison.Ordinal);
        Assert.Contains($"{BaustoffeRechenweg.Rest(e.RestBreiteCm)} cm", text, StringComparison.Ordinal);
        Assert.Contains($"{BaustoffeRechenweg.Rest(e.RestHoeheCm)} cm", text, StringComparison.Ordinal);
        Assert.Contains($"sind das {e.RestflaecheProzent} %", text, StringComparison.Ordinal);
        if (e.Biegung is { } biegung)
        {
            Assert.Contains($"sind das {biegung.Prozent} %", text, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("14.0", "14")]
    [InlineData("0.550", "0,55")]
    [InlineData("8064", "8.064")]
    [InlineData("4.55", "4,55")]
    public void A_number_shows_the_decimals_it_has_and_no_more(string value, string shown) =>
        Assert.Equal(shown, BaustoffeRechenweg.Zahl(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Lengths_show_one_decimal()
    {
        Assert.Equal("2,4 cm", BaustoffeRechenweg.Cm(24m));
        Assert.Equal("14,0", BaustoffeRechenweg.Rest(14m));
    }

    [Theory]
    [InlineData(Brandseiten.UntenUndSeiten, "Balken")]
    [InlineData(Brandseiten.AlleSeiten, "Stütze")]
    [InlineData(Brandseiten.EineSeite, "Decke")]
    public void Each_choice_of_sides_is_named_in_full(Brandseiten seiten, string bauteil) =>
        Assert.Contains(bauteil, BaustoffeRechenweg.Name(seiten), StringComparison.Ordinal);

    [Fact]
    public void Unknown_sides_have_no_name() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => BaustoffeRechenweg.Name((Brandseiten)99));

    [Fact]
    public void An_unknown_wood_has_no_name() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => BaustoffeRechenweg.Name((Holzart)99));
}
