using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Baustoffe.Tests;

public class BaustoffinhalteTests
{
    public static TheoryData<BaustoffeSeite> Seiten => [.. Enum.GetValues<BaustoffeSeite>()];

    [Theory]
    [MemberData(nameof(Seiten))]
    public void Every_tab_has_sections_with_lines_and_a_source(BaustoffeSeite seite)
    {
        var abschnitte = Baustoffinhalte.Of(seite);

        Assert.NotEmpty(abschnitte);
        Assert.All(abschnitte, a =>
        {
            Assert.False(string.IsNullOrWhiteSpace(a.Titel));
            Assert.NotEmpty(a.Zeilen);
            Assert.StartsWith("Quelle: ", a.Quelle, StringComparison.Ordinal);
            Assert.Equal(a.Hinweise.Count > 0, a.HasHinweise);
        });
    }

    [Fact]
    public void Each_tab_has_its_own_content()
    {
        Assert.Same(Baustoffinhalte.Holz, Baustoffinhalte.Of(BaustoffeSeite.Holz));
        Assert.Same(Baustoffinhalte.Stahl, Baustoffinhalte.Of(BaustoffeSeite.Stahl));
        Assert.Same(Baustoffinhalte.Beton, Baustoffinhalte.Of(BaustoffeSeite.Beton));
        Assert.Same(Baustoffinhalte.Mauerwerk, Baustoffinhalte.Of(BaustoffeSeite.Mauerwerk));
        Assert.Throws<ArgumentOutOfRangeException>(() => Baustoffinhalte.Of((BaustoffeSeite)99));
    }

    // The values of the CGDIS handout, as it states them.
    [Fact]
    public void Steel_loses_strength_from_470_degrees_and_keeps_half_at_500_and_30_per_cent_at_700()
    {
        var festigkeit = Baustoffinhalte.Stahl[0].Zeilen;

        Assert.Equal(["AB 470 °C", "500 °C", "700 °C"], festigkeit.Select(z => z.Schluessel));
        Assert.Contains("Hälfte", festigkeit[1].Text, StringComparison.Ordinal);
        Assert.Contains("30 %", festigkeit[2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Concrete_is_expected_to_fail_from_600_degrees() =>
        Assert.Contains(Baustoffinhalte.Beton[0].Zeilen, z => z.Text.Contains("600 °C", StringComparison.Ordinal));

    [Fact]
    public void A_plain_line_has_a_bullet() =>
        Assert.Equal(new ReferenzZeile("•", "Risse"), ReferenzZeile.Bullet("Risse"));

    [Fact]
    public void Both_sources_are_listed() =>
        Assert.Equal(2, Baustoffinhalte.Quellen.Count);
}
