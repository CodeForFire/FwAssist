using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Schneelast.Tests;

public class SchneelastinhalteTests
{
    [Fact]
    public void The_einsatz_tab_goes_from_whose_task_it_is_to_clearing_the_roof() =>
        Assert.Equal(
            ["AUFGABE DER FEUERWEHR?", "EINSTURZGEFAHR ERKENNEN", "VOR DEM BETRETEN", "SO WIRD GEMESSEN", "DACH RÄUMEN"],
            Schneelastinhalte.Einsatz.Select(a => a.Titel));

    [Fact]
    public void Every_section_has_lines_and_names_its_source() =>
        Assert.All(Schneelastinhalte.Einsatz, a =>
        {
            Assert.NotEmpty(a.Zeilen);
            Assert.StartsWith("Quelle: ", a.Quelle, StringComparison.Ordinal);
        });

    [Fact]
    public void Only_the_measuring_has_a_drawing_and_it_is_described()
    {
        var zeichnung = Assert.Single(Schneelastinhalte.Einsatz, a => a.HasZeichnung).Zeichnung;

        Assert.Equal(Schneelastinhalte.RohrZeichnung, zeichnung?.Key);
        Assert.Contains("senkrecht zur Dachfläche", zeichnung?.Name, StringComparison.Ordinal);
    }

    // The points a crew gets hurt or a roof brought down by, if they went missing.
    [Theory]
    [InlineData("EINSTURZGEFAHR ERKENNEN", "Dach nicht betreten")]
    [InlineData("VOR DEM BETRETEN", "Gegen Absturz sichern")]
    [InlineData("VOR DEM BETRETEN", "Lichtkuppeln")]
    [InlineData("SO WIRD GEMESSEN", "senkrecht zur Dachfläche")]
    [InlineData("DACH RÄUMEN", "nie eine Seite zuerst ganz")]
    [InlineData("DACH RÄUMEN", "Räumplan")]
    public void What_must_not_be_missed_is_there(string abschnitt, string text) =>
        Assert.Contains(
            Schneelastinhalte.Einsatz.Single(a => a.Titel == abschnitt).Zeilen,
            z => z.Text.Contains(text, StringComparison.Ordinal));

    [Fact]
    public void An_abbreviation_is_on_the_page_only_while_its_tab_is_chosen()
    {
        var page = new SchneelastViewModel(new InMemoryHelperSettings(), new InMemoryHelperSettings());
        var kurz = Assert.Single(page.Abkuerzungen, a => a.Kurz == "kN/m²");

        Assert.True(kurz.IsAuf(page.AktuelleSeite));
        page.IsEinsatz = true;
        Assert.False(kurz.IsAuf(page.AktuelleSeite));
    }
}
