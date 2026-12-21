using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Elektro.Tests;

public class ElektroinhalteTests
{
    private const string N = "\u00A0";

    public static TheoryData<ElektroSeite> Seiten => new(Enum.GetValues<ElektroSeite>());

    private static IEnumerable<ReferenzAbschnitt> Alle =>
        Enum.GetValues<ElektroSeite>().SelectMany(Elektroinhalte.Of);

    private static List<string> Texts(IReadOnlyList<ReferenzAbschnitt> abschnitte) =>
        abschnitte.SelectMany(a => a.Zeilen.Select(z => z.Text).Concat(a.Hinweise)).ToList();

    private static ReferenzAbschnitt Section(IReadOnlyList<ReferenzAbschnitt> abschnitte, string titel) =>
        Assert.Single(abschnitte, a => a.Titel == titel);

    private static string Line(ReferenzAbschnitt abschnitt, string schluessel) =>
        Assert.Single(abschnitt.Zeilen, z => z.Schluessel == schluessel).Text;

    private static void AssertSaid(IReadOnlyList<ReferenzAbschnitt> abschnitte, string fact) =>
        Assert.Contains(Texts(abschnitte), t => t.Contains(fact, StringComparison.Ordinal));

    [Theory]
    [MemberData(nameof(Seiten))]
    public void Every_section_names_a_listed_source(ElektroSeite seite)
    {
        var abschnitte = Elektroinhalte.Of(seite);

        Assert.NotEmpty(abschnitte);
        Assert.All(abschnitte, a =>
        {
            Assert.StartsWith("Quelle: ", a.Quelle, StringComparison.Ordinal);
            Assert.True(
                Elektroinhalte.Kurzquellen.Any(q => a.Quelle.Contains(q, StringComparison.Ordinal)),
                $"{a.Titel}: {a.Quelle}");
            Assert.NotEmpty(a.Zeilen);
        });
    }

    [Theory]
    [MemberData(nameof(Seiten))]
    public void Every_line_has_a_key_and_a_text(ElektroSeite seite) =>
        Assert.All(Elektroinhalte.Of(seite).SelectMany(a => a.Zeilen), z =>
        {
            Assert.False(string.IsNullOrWhiteSpace(z.Schluessel));
            Assert.False(string.IsNullOrWhiteSpace(z.Text));
        });

    [Theory]
    [MemberData(nameof(Seiten))]
    public void A_number_never_wraps_apart_from_its_unit(ElektroSeite seite)
    {
        var abschnitte = Elektroinhalte.Of(seite);
        var texts = Texts(abschnitte).Concat(abschnitte.SelectMany(a => a.Zeilen.Select(z => z.Schluessel)));

        Assert.All(texts, t =>
            Assert.DoesNotMatch(@"\d (m|kV|V|bar|h|%|l/min)(\b|$)|(AC|DC|Tabelle|Bild|EN|IEC|Abschnitt) \d", t));
    }

    [Fact]
    public void Every_short_source_is_cited_and_listed_in_full()
    {
        Assert.Equal(9, Elektroinhalte.Quellen.Count);
        Assert.Equal(Elektroinhalte.Kurzquellen.Count, Elektroinhalte.Quellen.Count);
        Assert.All(Elektroinhalte.Kurzquellen, q => Assert.Contains(Alle, a => a.Quelle.Contains(q, StringComparison.Ordinal)));
        Assert.Contains(Elektroinhalte.Quellen, q => q.StartsWith("DIN VDE 0132 (VDE 0132):2018-07", StringComparison.Ordinal));
        Assert.Contains(Elektroinhalte.Quellen, q => q.StartsWith("brandwacht 4/2017", StringComparison.Ordinal));
    }

    [Fact]
    public void The_five_rules_come_in_their_order()
    {
        var regeln = Section(Elektroinhalte.Regeln, "FÜNF SICHERHEITSREGELN");

        Assert.Equal(["1", "2", "3", "4", "5"], regeln.Zeilen.Select(z => z.Schluessel));
        Assert.Equal(
            ["Freischalten", "Gegen Wiedereinschalten sichern", "Spannungsfreiheit feststellen", "Erden und kurzschließen"],
            regeln.Zeilen.Take(4).Select(z => z.Text));
        Assert.StartsWith("Benachbarte, unter Spannung stehende Teile", regeln.Zeilen[4].Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("NS", "1" + N + "m")]
    [InlineData("110" + N + "kV", "3" + N + "m")]
    [InlineData("220" + N + "kV", "4" + N + "m")]
    [InlineData("380" + N + "kV", "5" + N + "m")]
    [InlineData("?", "5" + N + "m")]
    public void The_approach_distances_follow_vde_0132(string level, string distance) =>
        Assert.EndsWith(": " + distance, Line(Section(Elektroinhalte.Abstand, "ANNÄHERUNG"), level), StringComparison.Ordinal);

    [Fact]
    public void Low_voltage_reaches_up_to_ac_1000_and_dc_1500_volts() =>
        Assert.StartsWith(
            "Bis AC" + N + "1" + N + "000" + N + "V oder DC" + N + "1" + N + "500" + N + "V",
            Line(Section(Elektroinhalte.Abstand, "ANNÄHERUNG"), "NS"),
            StringComparison.Ordinal);

    [Theory]
    [InlineData("mindestens 20" + N + "m Radius")]
    [InlineData("Mit kleinen Schritten verlassen")]
    [InlineData("Versuchsschaltung")]
    [InlineData("Erdschluss")]
    [InlineData("1,5" + N + "m")]
    public void The_abstand_tab_says(string fact) => AssertSaid(Elektroinhalte.Abstand, fact);

    [Fact]
    public void The_cm_guide_values_read_n_1_5_h_5_10()
    {
        var richtwerte = Section(Elektroinhalte.Loeschen, "CM-STRAHLROHR: RICHTWERTE");

        Assert.Equal("Niederspannung: Sprühstrahl 1" + N + "m, Vollstrahl 5" + N + "m", Line(richtwerte, "N"));
        Assert.Equal("Hochspannung: Sprühstrahl 5" + N + "m, Vollstrahl 10" + N + "m", Line(richtwerte, "H"));
        Assert.Contains("N-1-5, H-5-10", richtwerte.Hinweise[0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("NS", 1, 5)]
    [InlineData("30" + N + "kV", 3, 5)]
    [InlineData("110" + N + "kV", 3, 6)]
    [InlineData("220" + N + "kV", 4, 7)]
    [InlineData("380" + N + "kV", 5, 8)]
    public void Water_keeps_the_distances_of_table_5(string level, int spray, int jet) =>
        Assert.Equal(
            $"Sprühstrahl {spray}{N}m, Vollstrahl {jet}{N}m",
            Line(Section(Elektroinhalte.Loeschen, "WASSER, CM-STRAHLROHR"), level));

    [Theory]
    [InlineData("In Hochspannungsanlagen 2" + N + "m mehr")]
    [InlineData("mit Mundstück 5" + N + "m mehr, ohne 10" + N + "m mehr")]
    [InlineData("ab 5" + N + "% gesundheitsgefährdend, ab 8" + N + "% lebensbedrohlich")]
    [InlineData("Ein Schaumteppich, der ein spannungsführendes Teil berührt")]
    [InlineData("Dachrinnen")]
    public void The_loeschen_tab_says(string fact) => AssertSaid(Elektroinhalte.Loeschen, fact);

    [Fact]
    public void Foam_only_ever_goes_where_nothing_is_live()
    {
        var schaum = Section(Elektroinhalte.Loeschen, "SCHAUM");

        Assert.StartsWith("Nur in spannungsfreien Anlagenteilen", Line(schaum, "NS"), StringComparison.Ordinal);
        Assert.StartsWith("Nur in spannungsfreien Anlagenteilen", Line(schaum, "HS"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("NS", "0,10" + N + "m")]
    [InlineData("MS", "0,25" + N + "m")]
    [InlineData("110" + N + "kV", "1,10" + N + "m")]
    [InlineData("220" + N + "kV", "2,30" + N + "m")]
    [InlineData("380" + N + "kV", "3,50" + N + "m")]
    public void Each_level_names_its_insulator_length(string level, string length) =>
        Assert.EndsWith("Isolator etwa " + length, Line(Section(Elektroinhalte.Freileitung, "SPANNUNG ABSCHÄTZEN"), level), StringComparison.Ordinal);

    [Theory]
    [InlineData("bis 1" + N + "000" + N + "V Gleichspannung")]
    [InlineData("bis zum DC-Freischalter unter Spannung")]
    [InlineData("Mondlicht oder Scheinwerfer erzeugen keine gefährliche Spannung")]
    [InlineData("Module betreten")]
    [InlineData("Steckverbindungen trennen")]
    [InlineData("bis 24" + N + "h")]
    [InlineData("nicht sicher")]
    [InlineData("Calciumgluconat")]
    [InlineData("Sondervorschrift" + N + "661")]
    public void The_pv_and_speicher_tab_says(string fact) => AssertSaid(Elektroinhalte.PvSpeicher, fact);

    [Theory]
    [InlineData("Hochvoltkabel sind orange")]
    [InlineData("IEC" + N + "60417-5036")]
    [InlineData("Wartungsstecker (Service Disconnect)")]
    [InlineData("Die Hochvoltbatterie selbst bleibt unter Spannung")]
    [InlineData("Sinkt sie, ist eine Rückzündung trotzdem nicht ausgeschlossen")]
    [InlineData("Abschleppdienst")]
    [InlineData("ins Freie bringen")]
    public void The_e_fahrzeug_tab_says(string fact) => AssertSaid(Elektroinhalte.EFahrzeug, fact);

    [Fact]
    public void The_hv_system_is_switched_off_one_of_three_ways() =>
        Assert.Equal(["1", "2", "3"], Section(Elektroinhalte.EFahrzeug, "HOCHVOLTSYSTEM ABSCHALTEN").Zeilen.Select(z => z.Schluessel));

    [Theory]
    [InlineData("SPE-PRCD")]
    [InlineData("Umspannwerke")]
    [InlineData("Sagen, was noch unter Spannung steht")]
    public void The_einsatz_tab_says(string fact) => AssertSaid(Elektroinhalte.Einsatz, fact);

    [Fact]
    public void There_are_six_drawings_each_named_once()
    {
        var zeichnungen = Alle.Select(a => a.Zeichnung).OfType<ReferenzZeichnung>().ToList();

        Assert.Equal(
            ["Spannungstrichter", "Strahlrohrabstand", "Schaumteppich", "Freileitungen", "PvAnlage", "EFahrzeug"],
            zeichnungen.Select(z => z.Key));
        Assert.All(zeichnungen, z => Assert.False(string.IsNullOrWhiteSpace(z.Name)));
    }

    [Fact]
    public void Only_a_section_with_notes_or_a_drawing_says_so()
    {
        Assert.True(Section(Elektroinhalte.Regeln, "FÜNF SICHERHEITSREGELN").HasHinweise);
        Assert.False(Section(Elektroinhalte.Regeln, "STROMUNFALL").HasHinweise);
        Assert.True(Section(Elektroinhalte.Freileitung, "SPANNUNG ABSCHÄTZEN").HasZeichnung);
        Assert.False(Section(Elektroinhalte.Regeln, "STROMUNFALL").HasZeichnung);
    }

    [Fact]
    public void A_tab_it_does_not_know_shows_regeln() =>
        Assert.Same(Elektroinhalte.Regeln, Elektroinhalte.Of((ElektroSeite)99));

    [Fact]
    public void A_plain_line_takes_the_bullet_and_refuses_no_text()
    {
        Assert.Equal(new ReferenzZeile(ReferenzZeile.Punkt, "Module betreten"), ReferenzZeile.Bullet("Module betreten"));

        // The null is the point of the test: it is what a caller without nullable checks could pass.
#pragma warning disable CS8625
        Assert.Throws<ArgumentNullException>(() => ReferenzZeile.Bullet(null));
#pragma warning restore CS8625
    }
}
