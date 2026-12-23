using System.Text.RegularExpressions;
using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Strahlenschutz.Tests;

public partial class StrahlenschutzreferenzTests
{
    private const string N = Strahlenschutzreferenz.Nbsp;

    public static TheoryData<string> Titel => [.. Alle().Select(a => a.Titel)];

    [Fact]
    public void Einsatz_holds_the_referenzwerte_the_4a_regel_the_gefahrengruppen_the_grundsaetze_and_the_ausruestung() =>
        Assert.Equal(
            ["REFERENZWERTE", "4A-REGEL", "GEFAHRENGRUPPEN", "GRUNDSÄTZE IM EINSATZ", "SONDERAUSRÜSTUNG"],
            Strahlenschutzreferenz.Of(Modus.Einsatz).Select(a => a.Titel));

    [Fact]
    public void Strahlung_holds_the_strahlenarten_the_begriffe_the_abstandsgesetz_and_the_wirkung() =>
        Assert.Equal(
            ["STRAHLENARTEN", "BEGRIFFE", "ABSTANDSGESETZ", "BIOLOGISCHE WIRKUNG"],
            Strahlenschutzreferenz.Of(Modus.Strahlung).Select(a => a.Titel));

    [Fact]
    public void Tkz_holds_the_versandstueck_kategorien_below_its_rechner() =>
        Assert.Equal([Strahlenschutzreferenz.Versandstuecke], Strahlenschutzreferenz.Of(Modus.Tkz));

    [Theory]
    [MemberData(nameof(Titel))]
    public void Every_section_names_its_source_and_has_rows(string titel)
    {
        var abschnitt = Alle().Single(a => a.Titel == titel);

        Assert.StartsWith("Quelle: ", abschnitt.Quelle, StringComparison.Ordinal);
        Assert.NotEmpty(abschnitt.Zeilen);
        Assert.All(abschnitt.Zeilen, z => Assert.False(string.IsNullOrWhiteSpace(z.Schluessel) || string.IsNullOrWhiteSpace(z.Text)));
        Assert.Equal(abschnitt.Hinweise.Count > 0, abschnitt.HasHinweise);
    }

    [Fact]
    public void The_referenzwerte_are_the_constants_of_fwdv_500_from_the_lowest()
    {
        Assert.Equal(
            [
                $"1{N}mSv",
                $"20{N}mSv",
                $"100{N}mSv",
                $"250{N}mSv",
                $"500{N}mSv",
            ],
            Strahlenschutzreferenz.Referenzwerte.Zeilen.Select(z => z.Schluessel));
        Assert.Equal(20m, Strahlenschutzvorgaben.ReferenzwertSachgueter);
        Assert.Equal(100m, Strahlenschutzvorgaben.ReferenzwertMenschen);
        Assert.Equal(250m, Strahlenschutzvorgaben.ReferenzwertRettung);
        Assert.Equal(500m, Strahlenschutzvorgaben.ReferenzwertAusnahme);
        Assert.Equal(1m, Strahlenschutzvorgaben.ReferenzwertAusbildung);
        Assert.Contains("FwDV" + N + "500 (2022) 2.3.2 und 2.4.1", Strahlenschutzreferenz.Referenzwerte.Quelle, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_referenzwert_names_its_einsatzanlass()
    {
        var text = Strahlenschutzreferenz.Referenzwerte.Zeilen.Select(z => z.Text).ToList();

        Assert.StartsWith("Einsatz zum Schutz der Umwelt oder von Sachgütern. Früher 15" + N + "mSv", text[1], StringComparison.Ordinal);
        Assert.Equal("Einsatz zum Schutz von Menschenleben oder der Gesundheit.", text[2]);
        Assert.StartsWith("Einmal im Leben je Einsatzkraft. Einsatz zur Rettung von Menschenleben", text[3], StringComparison.Ordinal);
        Assert.Contains("wenn 250" + N + "mSv überschritten werden können", text[4], StringComparison.Ordinal);
        Assert.Equal("Aus- und Fortbildung: Die Körperdosis darf 1" + N + "mSv pro Kalenderjahr nicht überschreiten.", text[0]);
        Assert.Contains(
            "Gebärmutter höchstens 2" + N + "mSv im Monat.",
            Strahlenschutzreferenz.Referenzwerte.Hinweise[1],
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_4a_regel_names_its_four_as()
    {
        Assert.Equal(
            ["Abstand halten", "Aufenthalts­dauer begrenzen", "Abschirmung nutzen", "Aktivität begrenzen"],
            Strahlenschutzreferenz.VierA.Zeilen.Select(z => z.Schluessel));
    }

    [Fact]
    public void The_grenze_des_gefahrenbereichs_is_the_constant_the_warngeraet_is_set_to()
    {
        var grenze = $"25{N}µSv/h";

        Assert.Equal(25m, Strahlenschutzvorgaben.GrenzwertGefahrenbereich);
        Assert.Equal(grenze, Strahlenschutzreferenz.Grundsaetze.Zeilen[0].Schluessel);
        Assert.Contains(grenze, Strahlenschutzreferenz.Grundsaetze.Zeilen[0].Text, StringComparison.Ordinal);
        Assert.Contains(grenze, Strahlenschutzreferenz.Sonderausruestung.Zeilen[2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_versandstueck_kategorien_follow_adr_table_5_1_5_3_4()
    {
        var zeilen = Strahlenschutzreferenz.Versandstuecke.Zeilen;

        Assert.Equal(["I-WEISS", "II-GELB", "III-GELB", "III-GELB"], zeilen.Select(z => z.Schluessel));
        Assert.Equal($"Zettel 7A. TKZ 0. Oberfläche höchstens 0,005{N}mSv/h.", zeilen[0].Text);
        Assert.Equal($"Zettel 7B. TKZ über 0 bis 1. Oberfläche höchstens 0,5{N}mSv/h.", zeilen[1].Text);
        Assert.Equal($"Zettel 7C. TKZ über 1 bis 10. Oberfläche höchstens 2{N}mSv/h.", zeilen[2].Text);
        Assert.Equal(
            $"TKZ über 10 oder Oberfläche über 2{N}mSv/h (höchstens 10{N}mSv/h): nur unter ausschließlicher Verwendung.",
            zeilen[3].Text);
        Assert.Contains("ADR Tabelle 5.1.5.3.4", Strahlenschutzreferenz.Versandstuecke.Quelle, StringComparison.Ordinal);
    }

    [Fact]
    public void The_abstandsgesetz_table_is_what_the_tkz_rechner_gives()
    {
        var zeilen = Strahlenschutzreferenz.Abstandsgesetz.Zeilen;

        Assert.Equal(
            [($"1{N}m", $"100{N}µSv/h"), ($"2{N}m", $"25{N}µSv/h"), ($"4{N}m", $"6,3{N}µSv/h"), ($"10{N}m", $"1,0{N}µSv/h")],
            zeilen.Select(z => (z.Schluessel, z.Text)));
        foreach (var (meter, zeile) in Strahlenschutzreferenz.AbstandsgesetzMeter.Zip(zeilen))
        {
            var dosis = StrahlenRechner.Abstand(Strahlenschutzreferenz.AbstandsgesetzBeispiel, 1m, meter);
            Assert.Equal(StrahlenRechenweg.Dosis(dosis).Replace(' ', ' '), zeile.Text);
        }
    }

    [Fact]
    public void The_biologische_wirkung_gives_every_dose_in_sievert_and_says_how_gray_converts()
    {
        var wirkung = Strahlenschutzreferenz.Wirkung;

        Assert.Equal(
            [$"über 0,5{N}Sv", $"unter 1{N}Sv", $"1 bis 6{N}Sv", $"5 bis 20{N}Sv", $"über 15{N}Sv"],
            wirkung.Zeilen.Select(z => z.Schluessel));
        Assert.StartsWith($"Typischer Schwellenwert (500{N}mSv)", wirkung.Zeilen[0].Text, StringComparison.Ordinal);
        Assert.Contains($"Bei Gamma und Beta ist 1{N}Gy (Gray) = 1{N}Sv. Bei Alpha und Neutronen sind es mehr{N}Sv.", wirkung.Hinweise);
        Assert.Contains($"StrlSchV Anlage{N}18", wirkung.Quelle, StringComparison.Ordinal);
    }

    [Fact]
    public void The_faustregel_without_a_source_is_gone() =>
        Assert.DoesNotContain(Texte(), t => t.Contains("Faustregel", StringComparison.Ordinal) || t.Contains("MBq · 1", StringComparison.Ordinal));

    [Fact]
    public void A_number_and_its_unit_never_wrap_apart()
    {
        var gebrochen = Texte().Where(t => UnitAfterPlainSpace().IsMatch(t)).ToList();

        Assert.Empty(gebrochen);
    }

    [Fact]
    public void The_bfs_and_the_fwdv_500_are_named_where_they_are_used()
    {
        Assert.Contains("BfS, „Was ist ionisierende Strahlung?“", Strahlenschutzreferenz.Strahlenarten.Quelle, StringComparison.Ordinal);
        Assert.Contains("BfS, „Wie wirkt Strahlung?“", Strahlenschutzreferenz.Wirkung.Quelle, StringComparison.Ordinal);
        Assert.Contains("„Folgen eines Strahlenunfalls“", Strahlenschutzreferenz.Wirkung.Quelle, StringComparison.Ordinal);
        Assert.Contains("Anlage" + N + "2", Strahlenschutzreferenz.VierA.Quelle, StringComparison.Ordinal);
        Assert.Contains("2.1, 2.2 und 2.4.2.5", Strahlenschutzreferenz.Gefahrengruppen.Quelle, StringComparison.Ordinal);
    }

    private static IEnumerable<ReferenzAbschnitt> Alle() =>
        Enum.GetValues<Modus>().SelectMany(Strahlenschutzreferenz.Of);

    private static IEnumerable<string> Texte() =>
        Alle().SelectMany(a => a.Zeilen.SelectMany(z => new[] { z.Schluessel, z.Text }).Concat(a.Hinweise).Append(a.Quelle).Append(a.Titel));

    // A digit, a plain space, then a unit: the phone may break the line between them.
    [GeneratedRegex(@"\d (mSv|µSv|Sv|Gy|MBq|Bq|m|mm|cm)\b")]
    private static partial Regex UnitAfterPlainSpace();
}
