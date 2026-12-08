namespace FwAssist.Helpers.Stoppuhr.Tests;

public class ZeitmarkeTests
{
    // The Zeitnehmer calls out „60 Sekunden“, so that is what the screen says (#174).
    [Theory]
    [InlineData(60, "60 s")]
    [InlineData(180, "180 s")]
    [InlineData(300, "300 s")]
    public void A_zeitansage_reads_in_seconds(int seconds, string expected)
    {
        var marke = new Zeitmarke(TimeSpan.FromSeconds(seconds), Leistungspruefung.Zeitansage, InSekunden: true);

        Assert.Equal(expected, marke.Zeit);
    }

    [Fact]
    public void An_own_mark_reads_in_minutes_and_seconds_as_it_was_typed()
    {
        var marke = new Zeitmarke(TimeSpan.FromSeconds(90), "Wasser am Verteiler");

        Assert.False(marke.InSekunden);
        Assert.Equal("01:30", marke.Zeit);
    }

    [Fact]
    public void Every_zeitansage_of_a_leistungspruefung_reads_in_seconds()
    {
        Assert.All(Leistungspruefung.Vorgaben.SelectMany(v => v.Marken), m => Assert.True(m.InSekunden));
    }
}
