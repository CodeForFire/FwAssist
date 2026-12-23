using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Erstmassnahmen.Tests;

public class ErstmassnahmeninhalteTests
{
    public static TheoryData<ErstmassnahmenSeite> Seiten => new(Enum.GetValues<ErstmassnahmenSeite>());

    private static List<string> Texts(IReadOnlyList<ReferenzAbschnitt> abschnitte) =>
        abschnitte.SelectMany(a => a.Zeilen.Select(z => z.Text).Concat(a.Hinweise)).ToList();

    private static ReferenzAbschnitt Section(IReadOnlyList<ReferenzAbschnitt> abschnitte, string titel) =>
        Assert.Single(abschnitte, a => a.Titel == titel);

    private static void AssertSaid(IReadOnlyList<ReferenzAbschnitt> abschnitte, string fact) =>
        Assert.Contains(Texts(abschnitte), t => t.Contains(fact, StringComparison.Ordinal));

    [Theory]
    [MemberData(nameof(Seiten))]
    public void Every_section_names_a_listed_source(ErstmassnahmenSeite seite)
    {
        var abschnitte = Erstmassnahmeninhalte.Of(seite);

        Assert.NotEmpty(abschnitte);
        Assert.All(abschnitte, a =>
        {
            Assert.StartsWith("Quelle: ", a.Quelle, StringComparison.Ordinal);
            Assert.True(
                a.Quelle.Contains(Erstmassnahmeninhalte.FwDv, StringComparison.Ordinal)
                    || a.Quelle.Contains(Erstmassnahmeninhalte.Dfv, StringComparison.Ordinal),
                $"{a.Titel}: {a.Quelle}");
            Assert.NotEmpty(a.Zeilen);
        });
    }

    [Theory]
    [MemberData(nameof(Seiten))]
    public void Every_line_has_a_key_and_a_text(ErstmassnahmenSeite seite) =>
        Assert.All(Erstmassnahmeninhalte.Of(seite).SelectMany(a => a.Zeilen), z =>
        {
            Assert.False(string.IsNullOrWhiteSpace(z.Schluessel));
            Assert.False(string.IsNullOrWhiteSpace(z.Text));
        });

    [Fact]
    public void Both_sources_are_listed_in_full()
    {
        Assert.Contains(Erstmassnahmeninhalte.Quellen, q => q.StartsWith("FwDV 500", StringComparison.Ordinal) && q.Contains("Januar 2022", StringComparison.Ordinal));
        Assert.Contains(Erstmassnahmeninhalte.Quellen, q => q.Contains("DFV/AGBF", StringComparison.Ordinal) && q.Contains("4. Februar 2025", StringComparison.Ordinal));
    }

    [Fact]
    public void The_gams_tab_opens_with_the_four_letters_in_order()
    {
        var gams = Erstmassnahmeninhalte.Gams[0];

        Assert.Equal("GAMS-REGEL", gams.Titel);
        Assert.Equal(["G", "A", "M", "S"], gams.Zeilen.Select(z => z.Schluessel));
        Assert.Equal(
            ["Gefahr erkennen", "Absperren", "Menschenrettung durchführen", "Spezialkräfte alarmieren"],
            gams.Zeilen.Select(z => z.Text));
        Assert.Contains("1.5.3.2", gams.Quelle, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("mindestens 50\u00A0m Abstand zum gemeldeten Objekt")]
    [InlineData("Möglichst mit dem Wind anfahren")]
    [InlineData("nicht in Senken aufstellen")]
    [InlineData("gilt als kontaminiert und bleibt dort")]
    [InlineData("Mindestens Schutzkleidung Form 1 und Isoliergerät")]
    [InlineData("Sofort-Dekon an der Grenze zum Gefahrenbereich")]
    [InlineData("Brandschutz sicherstellen")]
    [InlineData("spätestens 15\u00A0Minuten")]
    [InlineData("Kontaminiertes Löschwasser zurückhalten")]
    public void The_gams_tab_says(string fact) => AssertSaid(Erstmassnahmeninhalte.Gams, fact);

    [Fact]
    public void The_three_areas_carry_their_colour_name_and_distance_from_the_inside_out()
    {
        var bereiche = Section(Erstmassnahmeninhalte.Absperren, "BEREICHE UM DAS SCHADENOBJEKT").Zeilen;

        Assert.Equal(["ROT", "GELB", "GRÜN"], bereiche.Select(z => z.Schluessel));
        Assert.StartsWith("Gefahrenbereich, mindestens ca. 50\u00A0m.", bereiche[0].Text, StringComparison.Ordinal);
        Assert.StartsWith("Absperrbereich, mindestens ca. 100\u00A0m.", bereiche[2].Text, StringComparison.Ordinal);
        Assert.StartsWith("Übergangsbereich, wenn nötig, mindestens ca. 50\u00A0m.", bereiche[1].Text, StringComparison.Ordinal);
        Assert.Contains("Polizei", bereiche[2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Only_the_three_areas_have_a_drawing_and_its_name_says_the_normal_and_the_explosive_distances()
    {
        var mitZeichnung = Assert.Single(
            Enum.GetValues<ErstmassnahmenSeite>().SelectMany(Erstmassnahmeninhalte.Of),
            a => a.HasZeichnung);

        Assert.Equal("BEREICHE UM DAS SCHADENOBJEKT", mitZeichnung.Titel);
        Assert.Equal("Bereiche", mitZeichnung.Zeichnung?.Key);
        Assert.All(["50\u00A0m", "100\u00A0m", "500\u00A0m", "1000\u00A0m"], d =>
            Assert.Contains(" " + d, mitZeichnung.Zeichnung?.Name, StringComparison.Ordinal));
        Assert.Contains("4.4.2.1", mitZeichnung.Quelle, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("bis auf 5\u00A0m heranziehen")]
    [InlineData("Gefahrenbereich erheblich erweitern, jede Deckung nutzen")]
    [InlineData("Gefahrenbereich mindestens 500\u00A0m, Absperrbereich 1000\u00A0m")]
    [InlineData("nach Prozent der unteren Explosionsgrenze (UEG)")]
    [InlineData("nicht rauchen, essen oder trinken")]
    public void The_absperren_tab_says(string fact) => AssertSaid(Erstmassnahmeninhalte.Absperren, fact);

    [Fact]
    public void The_erkunden_tab_asks_the_five_questions_and_lists_the_four_levels()
    {
        Assert.Equal(
            ["Was ist passiert?", "Was tritt aus?", "Wie viel?", "Wohin?", "Richtig?"],
            Section(Erstmassnahmeninhalte.Erkunden, "LAGE ERKUNDEN").Zeilen.Select(z => z.Text[..(z.Text.IndexOf('?', StringComparison.Ordinal) + 1)]));
        Assert.Equal(
            ["1", "2", "3", "4"],
            Section(Erstmassnahmeninhalte.Erkunden, "INFORMATIONEN, STUFE FÜR STUFE").Zeilen.Select(z => z.Schluessel));
    }

    [Theory]
    [InlineData("ERI-Cards")]
    [InlineData("TUIS")]
    [InlineData("Buchstabiertafel")]
    [InlineData("Behälter mit unbekanntem Inhalt nicht öffnen")]
    [InlineData("Schutzkleidung Form 3")]
    [InlineData("die wichtigste Aufgabe des Erkundungstrupps")]
    public void The_erkunden_tab_says(string fact) => AssertSaid(Erstmassnahmeninhalte.Erkunden, fact);

    [Fact]
    public void The_electronic_befoerderungspapier_says_how_to_spot_it_and_how_the_data_arrives()
    {
        var section = Section(Erstmassnahmeninhalte.Erkunden, "ELEKTRONISCHES BEFÖRDERUNGSPAPIER");
        var texts = string.Join(" ", section.Zeilen.Select(z => z.Text));

        Assert.Contains("Seit 2016", texts, StringComparison.Ordinal);
        Assert.Contains("Tafel mit „e“", texts, StringComparison.Ordinal);
        Assert.Contains("Leitstelle", texts, StringComparison.Ordinal);
        Assert.Contains("Kfz-Kennzeichen", texts, StringComparison.Ordinal);
        Assert.Contains("Melder", texts, StringComparison.Ordinal);
        Assert.Contains("Nicht über Funk vorlesen lassen", texts, StringComparison.Ordinal);
        Assert.Equal("Quelle: " + Erstmassnahmeninhalte.Dfv, section.Quelle);
    }

    [Theory]
    [MemberData(nameof(Seiten))]
    public void A_number_never_wraps_apart_from_its_unit(ErstmassnahmenSeite seite) =>
        Assert.All(Texts(Erstmassnahmeninhalte.Of(seite)), t =>
            Assert.DoesNotMatch(@"\d (m|Minuten)\b", t));

    [Fact]
    public void Only_a_section_with_notes_shows_its_notes()
    {
        Assert.True(Section(Erstmassnahmeninhalte.Gams, "GAMS-REGEL").HasHinweise);
        Assert.False(Section(Erstmassnahmeninhalte.Gams, "MENSCHENRETTUNG").HasHinweise);
    }

    [Fact]
    public void A_tab_it_does_not_know_shows_gams() =>
        Assert.Same(Erstmassnahmeninhalte.Gams, Erstmassnahmeninhalte.Of((ErstmassnahmenSeite)99));
}
