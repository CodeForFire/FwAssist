namespace FwAssist.Helpers.Stoppuhr.Tests;

public class LeistungspruefungTests
{
    // The Höchstzeiten and sections of the Richtlinien Bayern 03-001 (Stand 2010/2013) and 03-002 (2010).
    [Theory]
    [InlineData("lp-brand-1", "BRAND I", 190, "Löscheinsatz", "Abschnitt 13", "„Zum Einsatz fertig!“")]
    [InlineData("lp-brand-2", "BRAND II", 240, "Löscheinsatz", "Abschnitt 14", "„Zum Einsatz fertig!“")]
    [InlineData("lp-brand-3", "BRAND III", 300, "Löscheinsatz", "Abschnitt 15", "„Zum Einsatz fertig!“")]
    [InlineData("lp-thl-a", "THL A", 300, "Hilfeleistungseinsatz", "Abschnitt 12.3", "„Absitzen!“")]
    [InlineData("lp-thl-b", "THL B", 240, "Hilfeleistungseinsatz", "Abschnitt 13.3", "„Absitzen!“")]
    public void Each_leistungspruefung_has_its_hoechstzeit_start_and_source(string id, string label, int seconds, string pruefung, string section, string start)
    {
        var vorgabe = Assert.Single(Leistungspruefung.Vorgaben, v => v.Id == id);

        Assert.Equal(label, vorgabe.Label);
        Assert.Equal(TimeSpan.FromSeconds(seconds), vorgabe.Hoechstzeit);
        Assert.Contains(pruefung, vorgabe.Source, StringComparison.Ordinal);
        Assert.EndsWith(section, vorgabe.Source, StringComparison.Ordinal);
        Assert.EndsWith(start, vorgabe.Start, StringComparison.Ordinal);
    }

    // The Zeitnehmer announces every full minute up to the Höchstzeit: 1, 2 and 3 minutes for 190 s.
    [Theory]
    [InlineData("lp-brand-1", 3)]
    [InlineData("lp-brand-2", 4)]
    [InlineData("lp-brand-3", 5)]
    [InlineData("lp-thl-a", 5)]
    [InlineData("lp-thl-b", 4)]
    public void The_marks_are_the_zeitansagen_at_every_full_minute(string id, int minutes)
    {
        var vorgabe = Assert.Single(Leistungspruefung.Vorgaben, v => v.Id == id);

        Assert.Equal(
            Enumerable.Range(1, minutes).Select(m => new Zeitmarke(TimeSpan.FromMinutes(m), Leistungspruefung.Zeitansage, InSekunden: true)),
            vorgabe.Marken);
    }

    [Fact]
    public void The_vorgaben_come_brand_first_in_order_of_the_richtlinie() =>
        Assert.Equal(["lp-brand-1", "lp-brand-2", "lp-brand-3", "lp-thl-a", "lp-thl-b"], Leistungspruefung.Vorgaben.Select(v => v.Id));

    [Fact]
    public void Ohne_has_no_marks_and_no_limit()
    {
        Assert.Null(Zeitvorgabe.Ohne.Hoechstzeit);
        Assert.Empty(Zeitvorgabe.Ohne.Marken);
        Assert.Equal("ohne", Zeitvorgabe.Ohne.Id);
    }
}
