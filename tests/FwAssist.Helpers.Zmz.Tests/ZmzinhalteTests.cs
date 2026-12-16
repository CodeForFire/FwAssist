namespace FwAssist.Helpers.Zmz.Tests;

public class ZmzinhalteTests
{
    private static readonly string[] Abschnitte =
        ["ALLGEMEINES", "ERKUNDUNG", "ZUSTÄNDIG", "FÜHRUNG", "MASSNAHMEN", "BESONDERHEITEN"];

    private static IEnumerable<Section> AllSections =>
        Zmzinhalte.Lagen.SelectMany(k => k.Sections)
            .Concat(Zmzinhalte.Flugunfall)
            .Concat(Zmzinhalte.Regeln)
            .Concat(Zmzinhalte.SignalRegeln);

    private static IEnumerable<string> Texts(IEnumerable<Section> sections) =>
        sections.SelectMany(s => s.Lines).Select(l => l.Text);

    [Fact]
    public void Every_lage_with_content_has_one_card_in_the_handbooks_order()
    {
        Assert.Equal(Enum.GetValues<ZmzLage>(), Zmzinhalte.Lagen.Select(k => k.Lage));
        Assert.Equal(8, Zmzinhalte.Lagen.Count);
    }

    [Fact]
    public void Every_card_has_the_six_sections_of_a_taschenkarte_and_none_is_empty()
    {
        Assert.All(Zmzinhalte.Lagen, k =>
        {
            Assert.Equal(Abschnitte, k.Sections.Select(s => s.Title));
            Assert.All(k.Sections, s => Assert.NotEmpty(s.Lines));
        });
    }

    [Fact]
    public void Every_line_names_a_listed_source()
    {
        Assert.Equal(Zmzinhalte.SourceKeys.Count, Zmzinhalte.Sources.Count);
        Assert.All(AllSections.SelectMany(s => s.Lines), l => Assert.Contains(l.Source, Zmzinhalte.SourceKeys));
    }

    [Fact]
    public void No_line_is_blank_or_repeated_within_its_section()
    {
        Assert.All(AllSections, s =>
        {
            Assert.All(s.Lines, l => Assert.False(string.IsNullOrWhiteSpace(l.Text)));
            Assert.Equal(s.Lines.Count, s.Lines.Select(l => l.Text).Distinct(StringComparer.Ordinal).Count());
        });
    }

    [Fact]
    public void The_feldjaeger_number_is_the_handbooks()
    {
        Assert.Equal("0800 190 9999", Zmzinhalte.FeldjaegerNummer);
    }

    [Fact]
    public void Every_card_that_says_to_call_the_feldjaeger_gives_their_number()
    {
        Assert.All(
            Zmzinhalte.Lagen.Where(k => k.Lage is not (ZmzLage.Kaserne or ZmzLage.Flugfeld)),
            k => Assert.Contains(
                Texts(k.Sections.Where(s => s.Title == "MASSNAHMEN")),
                t => t.Contains(Zmzinhalte.FeldjaegerNummer, StringComparison.Ordinal)));
    }

    [Fact]
    public void The_flugunfall_page_gives_the_distances_and_the_unfalldienst()
    {
        var texts = Texts(Zmzinhalte.Flugunfall).ToList();

        Assert.Equal("02203 908 6666", Zmzinhalte.UnfalldienstNummer);
        Assert.Contains(texts, t => t.Contains("mindestens 300 m", StringComparison.Ordinal));
        Assert.Contains(texts, t => t.Contains("bis 1500 m", StringComparison.Ordinal));
        Assert.Contains(texts, t => t.Contains(Zmzinhalte.UnfalldienstNummer, StringComparison.Ordinal));
        Assert.Contains(texts, t => t.Contains("Atemmaske immer zuerst", StringComparison.Ordinal));
        Assert.All(Zmzinhalte.Flugunfall.SelectMany(s => s.Lines), l => Assert.Contains(l.Source, new[] { "FU", "GRC" }));
    }

    // The handbook's vehicle cards say "ggf.": a vest still protecting against a threat stays on.
    [Fact]
    public void Taking_off_the_schutzweste_before_a_rescue_depends_on_the_situation()
    {
        var lines = Texts(Zmzinhalte.Lagen.SelectMany(k => k.Sections))
            .Where(t => t.Contains("Schutzweste ablegen", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(2, lines.Count);
        Assert.All(lines, t => Assert.StartsWith("Wenn nötig und die Lage es zulässt:", t, StringComparison.Ordinal));
    }

    // The GRC, not the brochure, decides here: CPR for anyone unconscious who does not breathe
    // normally, Schnappatmung included, without a check for circulation. The Seitenlage is only for
    // someone who breathes normally.
    [Fact]
    public void Resuscitation_follows_the_grc_and_starts_without_normal_breathing()
    {
        var lines = Zmzinhalte.Flugunfall.SelectMany(s => s.Lines).ToList();
        var texts = lines.Select(l => l.Text).ToList();

        var seitenlage = Assert.Single(lines, l => l.Text.Contains("Seitenlage", StringComparison.Ordinal));
        var druecken = Assert.Single(lines, l => l.Text.Contains("Herzdruckmassage beginnen", StringComparison.Ordinal));
        Assert.StartsWith("Bewusstlos und atmet normal:", seitenlage.Text, StringComparison.Ordinal);
        Assert.StartsWith("Bewusstlos und keine normale Atmung, auch nur Schnappatmung:", druecken.Text, StringComparison.Ordinal);
        Assert.Equal("GRC", seitenlage.Source);
        Assert.Equal("GRC", druecken.Source);
        Assert.DoesNotContain(texts, t => t.Contains("Kreislauf", StringComparison.Ordinal));
    }

    [Fact]
    public void Evacuate_is_three_short_signals_of_one_second_repeated()
    {
        var signal = Zmzinhalte.Signale.Single(s => s.Original == "Evacuate");

        Assert.Equal([TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1)], signal.Toene.Select(t => t.Dauer));
        Assert.True(signal.Wiederholt);
    }

    [Fact]
    public void Cease_operations_is_one_long_signal_of_three_seconds()
    {
        var signal = Zmzinhalte.Signale.Single(s => s.Original == "Cease Operations – Quiet");

        Assert.Equal([TimeSpan.FromSeconds(3)], signal.Toene.Select(t => t.Dauer));
        Assert.False(signal.Wiederholt);
    }

    [Fact]
    public void Resume_operations_is_one_long_and_one_short_signal()
    {
        var signal = Zmzinhalte.Signale.Single(s => s.Original == "Resume Operations");

        Assert.Equal([Ton.Lang, Ton.Kurz], signal.Toene);
        Assert.False(signal.Wiederholt);
    }

    [Fact]
    public void A_short_sound_lasts_one_second_and_a_long_one_three()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), Ton.Kurz.Dauer);
        Assert.Equal(TimeSpan.FromSeconds(3), Ton.Lang.Dauer);
        Assert.False(Ton.Kurz.IsLang);
        Assert.True(Ton.Lang.IsLang);
    }

    [Fact]
    public void The_four_phases_name_their_taschenkarten_colour_in_words()
    {
        var phasen = Texts(Zmzinhalte.Regeln.Where(s => s.Title == "DIE VIER PHASEN")).ToList();

        Assert.Contains(phasen, t => t.StartsWith("Phase I,", StringComparison.Ordinal) && t.EndsWith("grün", StringComparison.Ordinal));
        Assert.Contains(phasen, t => t.StartsWith("Phase II,", StringComparison.Ordinal) && t.EndsWith("gelb", StringComparison.Ordinal));
        Assert.Contains(phasen, t => t.StartsWith("Phase III,", StringComparison.Ordinal) && t.EndsWith("orange", StringComparison.Ordinal));
        Assert.Contains(phasen, t => t.StartsWith("Phase IV,", StringComparison.Ordinal) && t.EndsWith("rot", StringComparison.Ordinal));
    }

    [Fact]
    public void All_fifteen_terms_of_the_handbook_are_explained_for_the_einsatzleiter()
    {
        Assert.Equal(15, Zmzinhalte.Begriffe.Count);
        Assert.Equal(15, Zmzinhalte.Begriffe.Select(b => b.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.All(Zmzinhalte.Begriffe, b =>
        {
            Assert.False(string.IsNullOrWhiteSpace(b.Kurz));
            Assert.False(string.IsNullOrWhiteSpace(b.FuerEinsatzleiter));
        });
    }
}
