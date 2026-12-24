using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Motorsaege.Tests;

public class MotorsaegeinhalteTests
{
    public static TheoryData<MotorsaegeSeite> Seiten => new(Enum.GetValues<MotorsaegeSeite>());

    private static IEnumerable<ReferenzAbschnitt> Alle =>
        Enum.GetValues<MotorsaegeSeite>().SelectMany(Motorsaegeinhalte.Of);

    private static List<string> Texts(IReadOnlyList<ReferenzAbschnitt> abschnitte) =>
        abschnitte.SelectMany(a => a.Zeilen.Select(z => z.Text).Concat(a.Hinweise)).ToList();

    private static ReferenzAbschnitt Section(IReadOnlyList<ReferenzAbschnitt> abschnitte, string titel) =>
        Assert.Single(abschnitte, a => a.Titel == titel);

    private static void AssertSaid(IReadOnlyList<ReferenzAbschnitt> abschnitte, string fact) =>
        Assert.Contains(Texts(abschnitte), t => t.Contains(fact, StringComparison.Ordinal));

    [Theory]
    [MemberData(nameof(Seiten))]
    public void Every_section_names_a_listed_source(MotorsaegeSeite seite)
    {
        var abschnitte = Motorsaegeinhalte.Of(seite);

        Assert.NotEmpty(abschnitte);
        Assert.All(abschnitte, a =>
        {
            Assert.StartsWith("Quelle: ", a.Quelle, StringComparison.Ordinal);
            Assert.True(
                Motorsaegeinhalte.Kurzquellen.Any(q => a.Quelle.Contains(q, StringComparison.Ordinal)),
                $"{a.Titel}: {a.Quelle}");
            Assert.NotEmpty(a.Zeilen);
        });
    }

    [Theory]
    [MemberData(nameof(Seiten))]
    public void Every_line_has_a_key_and_a_text(MotorsaegeSeite seite) =>
        Assert.All(Motorsaegeinhalte.Of(seite).SelectMany(a => a.Zeilen), z =>
        {
            Assert.False(string.IsNullOrWhiteSpace(z.Schluessel));
            Assert.False(string.IsNullOrWhiteSpace(z.Text));
        });

    [Theory]
    [MemberData(nameof(Seiten))]
    public void A_number_never_wraps_apart_from_its_unit(MotorsaegeSeite seite) =>
        Assert.All(Texts(Motorsaegeinhalte.Of(seite)), t =>
            Assert.DoesNotMatch(@"\d (m|cm|t|%)(\b|/|³|$)|(Modul|Ø|Fall|Technik|S\.|Klasse|Form) [\dA-D]\b", t));

    [Fact]
    public void Every_full_source_is_one_the_sections_cite()
    {
        Assert.Equal(11, Motorsaegeinhalte.Quellen.Count);
        Assert.Contains(Motorsaegeinhalte.Quellen, q => q.StartsWith("KUVB", StringComparison.Ordinal) && q.Contains("07.07.2021", StringComparison.Ordinal));
        Assert.Contains(Motorsaegeinhalte.Quellen, q => q.Contains("3. Auflage, Februar 2026", StringComparison.Ordinal));
        Assert.Contains(Motorsaegeinhalte.Quellen, q => q.StartsWith("LWF Merkblatt 12", StringComparison.Ordinal));
        Assert.Contains(Motorsaegeinhalte.Quellen, q => q.Contains("214-059 (November 2018)", StringComparison.Ordinal));
    }

    [Fact]
    public void Each_module_tab_opens_with_what_it_assumes()
    {
        Assert.Equal("MODUL A", Motorsaegeinhalte.ModulA[0].Titel);
        Assert.Contains("bis 20\u00A0cm Brusthöhen\u00ADdurchmesser (BHD)", Motorsaegeinhalte.ModulA[0].Zeilen[0].Text, StringComparison.Ordinal);
        Assert.Equal("MODUL B", Motorsaegeinhalte.ModulB[0].Titel);
        Assert.Contains("Setzt Modul\u00A0A voraus", Motorsaegeinhalte.ModulB[0].Zeilen[0].Text, StringComparison.Ordinal);
        Assert.Equal("MODUL C", Motorsaegeinhalte.ModulC[0].Titel);
        Assert.Contains("ohne stückweises Abtragen. Setzt Modul\u00A0A", Motorsaegeinhalte.ModulC[0].Zeilen[0].Text, StringComparison.Ordinal);
        Assert.Equal("MODUL D", Motorsaegeinhalte.ModulD[0].Titel);
        Assert.Contains("mit stückweisem Abtragen. Setzt Modul\u00A0B", Motorsaegeinhalte.ModulD[0].Zeilen[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_musterstock_carries_the_bavarian_measures()
    {
        var musterstock = Section(Motorsaegeinhalte.ModulB, "MUSTERSTOCK");

        Assert.Equal(["Fallkerb", "Fällrichtung", "Bruchleiste", "Bruchstufe"], musterstock.Zeilen.Select(z => z.Schluessel));
        Assert.StartsWith("1/5 bis 1/3\u00A0Ø tief, Dach 45° bis 60°", musterstock.Zeilen[0].Text, StringComparison.Ordinal);
        Assert.StartsWith("Mindestens 1/10\u00A0Ø", musterstock.Zeilen[2].Text, StringComparison.Ordinal);
        Assert.StartsWith("1/10\u00A0Ø über der Fallkerbsohle", musterstock.Zeilen[3].Text, StringComparison.Ordinal);
        Assert.Contains(Motorsaegeinhalte.BaySf, musterstock.Quelle, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("STANDARDFÄLLTECHNIK: STÜTZBAND", 4)]
    [InlineData("VORHÄNGERFÄLLTECHNIK: HALTEBAND", 3)]
    [InlineData("HERZSTECHSCHNITT", 4)]
    [InlineData("VOR JEDEM TRENNSCHNITT", 6)]
    public void A_sequence_in_modul_b_is_numbered_in_order(string titel, int schritte) =>
        Assert.Equal(
            Enumerable.Range(1, schritte).Select(i => i.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Section(Motorsaegeinhalte.ModulB, titel).Zeilen.Select(z => z.Schluessel));

    // The Fällheber is what tips the tree here; there is no wedge in this cut (#291).
    [Fact]
    public void The_faellheberschnitt_ends_with_the_faellheber_and_no_wedge()
    {
        var zeilen = Section(Motorsaegeinhalte.ModulA, "FÄLLHEBERSCHNITT").Zeilen;

        Assert.Equal("Mit dem Fällheber umdrücken", zeilen.Single(z => z.Schluessel == "4").Text);
        Assert.DoesNotContain(zeilen, z => z.Text.Contains("keil", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("STUFENSCHNITT")]
    [InlineData("KERBSCHNITT")]
    [InlineData("GEGENSCHNITT")]
    public void A_cut_in_the_korb_ends_at_the_astring(string titel)
    {
        var zeilen = Section(Motorsaegeinhalte.ModulC, titel).Zeilen;

        Assert.Equal(["1", "2", "3"], zeilen.Select(z => z.Schluessel));
        Assert.Contains("Stummel am Astring entfernen", zeilen[2].Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Nie über Schulterhöhe sägen")]
    [InlineData("2\u00A0m um die Säge")]
    [InlineData("Fällschnitt etwa 2/3\u00A0Ø")]
    [InlineData("bis etwa 12\u00A0cm BHD: ein Schnitt mit 20° bis 45°")]
    [InlineData("Immer zuerst die Druckseite, dann vorsichtig die Zugseite")]
    [InlineData("nicht abstützen")]
    public void The_modul_a_tab_says(string fact) => AssertSaid(Motorsaegeinhalte.ModulA, fact);

    [Theory]
    [InlineData("Nicht mit Schlagkeilen umkeilen")]
    [InlineData("negativer Bruchstufe: der Fällschnitt liegt unter der Fallkerbsohle")]
    [InlineData("Mehr als 1,5\u00A0m Rückhang: mit Seilwinde.")]
    [InlineData("Bis etwa 2,5\u00A0m seitlicher Neigung")]
    [InlineData("Keine Splintschnitte")]
    [InlineData("Maschine vor Säge")]
    [InlineData("Die Zugseite ist tödlich")]
    [InlineData("mindestens so lang wie der Wurzelteller hoch ist")]
    [InlineData("Zapfenschnitt")]
    public void The_modul_b_tab_says(string fact) => AssertSaid(Motorsaegeinhalte.ModulB, fact);

    [Theory]
    [InlineData("Doppelte Astlänge, mindestens 6\u00A0m")]
    [InlineData("Modul\u00A0A und\u00A0B genügen")]
    [InlineData("höchstens 15°")]
    [InlineData("Nur eine Person im Korb")]
    public void The_modul_c_tab_says(string fact) => AssertSaid(Motorsaegeinhalte.ModulC, fact);

    [Theory]
    [MemberData(nameof(KorbSeiten))]
    public void Both_korb_tabs_follow_kuvb_and_name_the_trenngitter_of_other_laender(MotorsaegeSeite seite)
    {
        var korb = Section(Motorsaegeinhalte.Of(seite), "IM KORB");

        Assert.Contains(korb.Zeilen, z => z.Text == "Ein Trenngitter ersetzt diese Schutzausrüstung nicht");
        Assert.Contains("In anderen Bundesländern kann ein Trenngitter vorgeschrieben sein.", korb.Hinweise);
        Assert.Contains(Motorsaegeinhalte.KuvbPsa, korb.Quelle, StringComparison.Ordinal);
    }

    public static TheoryData<MotorsaegeSeite> KorbSeiten => new(MotorsaegeSeite.ModulC, MotorsaegeSeite.ModulD);

    [Fact]
    public void The_rigging_brakes_with_a_halbmastwurf_or_a_poller_and_warns_against_negative_rigging()
    {
        var rigging = Section(Motorsaegeinhalte.ModulD, "EINFACHES RIGGING");

        Assert.Equal(["1", "2", "3", "4"], rigging.Zeilen.Select(z => z.Schluessel));
        Assert.Contains("Bandschlinge um den Stamm, Karabiner, Umlenkrolle", rigging.Zeilen[0].Text, StringComparison.Ordinal);
        Assert.Contains("mit Bandschlinge und Karabiner", rigging.Zeilen[1].Text, StringComparison.Ordinal);
        Assert.Contains("Halbmastwurf", rigging.Zeilen[2].Text, StringComparison.Ordinal);
        Assert.Contains("Poller", rigging.Zeilen[2].Text, StringComparison.Ordinal);
        Assert.Equal("Rigging", rigging.Zeichnung?.Key);

        AssertSaid(Motorsaegeinhalte.ModulD, "das 3- bis 10-fache seines Gewichts");
    }

    [Fact]
    public void The_weight_rule_gives_the_lwf_fresh_weights()
    {
        var gewicht = Section(Motorsaegeinhalte.ModulD, "GEWICHT ABSCHÄTZEN");

        Assert.Equal(
            ["Pappel", "Fichte, Tanne", "Kiefer", "Buche, Eiche"],
            gewicht.Zeilen.Skip(1).Select(z => z.Schluessel));
        Assert.Equal(
            ["0,7\u00A0t/m³", "0,8\u00A0t/m³", "0,9\u00A0t/m³", "1,1\u00A0t/m³"],
            gewicht.Zeilen.Skip(1).Select(z => z.Text));
        Assert.Contains(Motorsaegeinhalte.Lwf12, gewicht.Quelle, StringComparison.Ordinal);
    }

    [Fact]
    public void The_worked_weight_example_adds_up_from_the_figures_it_shows()
    {
        // Each step starts from the rounded figure before it, so it can be done again by hand.
        var volumen = Math.Round(0.8 * 0.4 * 0.4 * 2, 2);
        var gewicht = Math.Round(volumen * 1.1, 2);

        Assert.Equal(0.26, volumen, precision: 2);
        Assert.Equal(0.29, gewicht, precision: 2);
        Assert.Equal(0.9, Math.Round(gewicht * 3, 1), precision: 1);
        Assert.Equal(2.9, Math.Round(gewicht * 10, 1), precision: 1);
        AssertSaid(Motorsaegeinhalte.ModulD, "2 ≈ 0,26\u00A0m³, mal 1,1 ≈ 0,29\u00A0t. Fällt es ins Seil: 0,9 bis 2,9\u00A0t.");
    }

    [Theory]
    [InlineData("doppelter Baumlänge")]
    [InlineData("„Achtung, Baum fällt!“")]
    [InlineData("Für jeden Beteiligten eine")]
    [InlineData("Höhe ≈ Abstand zum Baum plus die eigene Größe")]
    [InlineData("Schnittschutzhose Form\u00A0C")]
    public void The_sicherheit_tab_says(string fact) => AssertSaid(Motorsaegeinhalte.Sicherheit, fact);

    [Theory]
    [InlineData("Keine Gefahr im Verzug: immer eine Fachfirma beauftragen")]
    [InlineData("Bis die Fachfirma übernimmt, veranlasst die Feuerwehr Absperrungen, um den Gefahrenbereich zu sichern")]
    [InlineData("Die Fachfirma hebt die Absperrung danach auf")]
    [InlineData("Die Entscheidung trifft der Einsatzleiter.")]
    [InlineData("am Folgetag oder nach Abflauen des Sturms")]
    [InlineData("zuerst prüfen: reicht Absperren?")]
    public void The_einsatz_tab_says(string fact) =>
        Assert.Contains(Texts(Motorsaegeinhalte.Einsatz), t => t.Contains(fact, StringComparison.OrdinalIgnoreCase));

    [Fact]
    public void A_rule_the_maintainer_set_says_so()
    {
        Assert.StartsWith("Quelle: " + Motorsaegeinhalte.Vorgabe, Section(Motorsaegeinhalte.Einsatz, "FACHFIRMA").Quelle, StringComparison.Ordinal);
        Assert.StartsWith("Quelle: " + Motorsaegeinhalte.Vorgabe, Section(Motorsaegeinhalte.ModulD, "KEIN NEGATIVES RIGGING").Quelle, StringComparison.Ordinal);
    }

    [Fact]
    public void There_are_seventeen_drawings_each_named_once()
    {
        var zeichnungen = Alle.Select(a => a.Zeichnung).OfType<ReferenzZeichnung>().ToList();

        Assert.Equal(17, zeichnungen.Count);
        Assert.Equal(17, zeichnungen.Select(z => z.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.All(zeichnungen, z => Assert.False(string.IsNullOrWhiteSpace(z.Name)));
    }

    [Fact]
    public void Only_a_section_with_notes_or_a_drawing_says_so()
    {
        Assert.True(Section(Motorsaegeinhalte.ModulA, "MODUL A").HasHinweise);
        Assert.False(Section(Motorsaegeinhalte.ModulA, "BEVOR DIE SÄGE LÄUFT").HasHinweise);
        Assert.True(Section(Motorsaegeinhalte.ModulA, "FÄLLHEBERSCHNITT").HasZeichnung);
        Assert.False(Section(Motorsaegeinhalte.ModulA, "BEVOR DIE SÄGE LÄUFT").HasZeichnung);
    }

    [Fact]
    public void A_tab_it_does_not_know_shows_modul_a() =>
        Assert.Same(Motorsaegeinhalte.ModulA, Motorsaegeinhalte.Of((MotorsaegeSeite)99));

    [Fact]
    public void A_plain_line_takes_the_bullet_and_refuses_no_text()
    {
        Assert.Equal(new ReferenzZeile(ReferenzZeile.Punkt, "Keine Splintschnitte"), ReferenzZeile.Bullet("Keine Splintschnitte"));

        // The null is the point of the test: it is what a caller without nullable checks could pass.
#pragma warning disable CS8625
        Assert.Throws<ArgumentNullException>(() => ReferenzZeile.Bullet(null));
#pragma warning restore CS8625
    }
}
