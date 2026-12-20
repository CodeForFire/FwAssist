namespace FwAssist.Helpers.Baustoffe.Tests;

public class QuerschnittbildTests
{
    private static void Near(double expected, double actual) =>
        Assert.True(Math.Abs(expected - actual) <= 0.01, $"Expected {expected}, got {actual}.");

    private static void Near(Rechteck expected, Rechteck actual)
    {
        Near(expected.Links, actual.Links);
        Near(expected.Oben, actual.Oben);
        Near(expected.Breite, actual.Breite);
        Near(expected.Hoehe, actual.Hoehe);
    }

    private static Querschnittbild Of(Brandseiten seiten, decimal b, decimal h, decimal t) =>
        Querschnittbild.Of(seiten, b, h, HolzRechner.Rechne(Holzart.Vollholz, seiten, b, h, t));

    [Fact]
    public void A_tall_beam_fills_the_height_and_shows_its_layers_to_scale()
    {
        var bild = Of(Brandseiten.UntenUndSeiten, 14m, 24m, 30m);
        var scale = 160.0 / 24;

        Near(14 * scale, bild.Breite);
        Near(160, bild.Hoehe);
        Near(new Rechteck(2.4 * scale, 0, (14 - 4.8) * scale, (24 - 2.4) * scale), bild.Durchwaermt);
        Near(new Rechteck(3.1 * scale, 0, 7.8 * scale, 20.9 * scale), bild.Rest);
        Assert.Equal((true, true, false, true), (bild.FeuerLinks, bild.FeuerRechts, bild.FeuerOben, bild.FeuerUnten));
        Near(Querschnittbild.Rand + bild.Breite + 1, bild.RechteKante);
        Near(Querschnittbild.Rand + bild.Hoehe + 1, bild.UntereKante);
    }

    [Fact]
    public void A_wide_slab_fills_the_width_and_burns_from_below_only()
    {
        var bild = Of(Brandseiten.EineSeite, 40m, 10m, 30m);
        var scale = 110.0 / 40;

        Near(110, bild.Breite);
        Near(10 * scale, bild.Hoehe);
        Near(new Rechteck(0, 0, 110, (10 - 2.4) * scale), bild.Durchwaermt);
        Near(new Rechteck(0, 0, 40 * scale, 6.9 * scale), bild.Rest);
        Assert.Equal((false, false, false, true), (bild.FeuerLinks, bild.FeuerRechts, bild.FeuerOben, bild.FeuerUnten));
    }

    [Fact]
    public void A_column_burns_from_every_side()
    {
        var bild = Of(Brandseiten.AlleSeiten, 20m, 20m, 30m);
        var scale = 110.0 / 20;

        Near(new Rechteck(2.4 * scale, 2.4 * scale, 15.2 * scale, 15.2 * scale), bild.Durchwaermt);
        Near(new Rechteck(3.1 * scale, 3.1 * scale, 13.8 * scale, 13.8 * scale), bild.Rest);
        Assert.Equal((true, true, true, true), (bild.FeuerLinks, bild.FeuerRechts, bild.FeuerOben, bild.FeuerUnten));
    }

    [Theory]
    [InlineData(4, 24)]
    [InlineData(14, 2)]
    [InlineData(4.8, 24)]
    public void Once_the_char_meets_in_the_middle_nothing_but_char_is_drawn(double b, double h)
    {
        var bild = Of(Brandseiten.UntenUndSeiten, (decimal)b, (decimal)h, 30m);

        Assert.True(bild.Durchwaermt.Breite >= 0 && bild.Durchwaermt.Hoehe >= 0);
        Near(0, bild.Durchwaermt.Breite * bild.Durchwaermt.Hoehe);
        Near(0, bild.Rest.Breite);
        Near(0, bild.Rest.Hoehe);
    }
}
