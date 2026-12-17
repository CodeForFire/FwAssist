using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Tuis.Tests;

public class TuisinhalteTests
{
    private static IEnumerable<Notrufzentrale> Alle =>
        Tuisinhalte.WeitereLeitstellen.Prepend(Tuisinhalte.NationalResponseCenter);

    [Fact]
    public void The_flyer_lists_thirteen_notrufzentralen_twelve_of_them_folded()
    {
        Assert.Equal(13, Alle.Count());
        Assert.Equal(12, Tuisinhalte.WeitereLeitstellen.Count);
        Assert.DoesNotContain(Tuisinhalte.NationalResponseCenter, Tuisinhalte.WeitereLeitstellen);
    }

    // The hint and the toggle name the number of folded Leitstellen: they must agree with the list.
    [Fact]
    public void The_hint_and_the_toggle_count_the_folded_leitstellen()
    {
        var count = Tuisinhalte.WeitereLeitstellen.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);

        Assert.Contains("(" + count + ")", Tuisinhalte.WeitereZeigen, StringComparison.Ordinal);
        Assert.Contains("Die " + count + " weiteren Leitstellen", Tuisinhalte.WeitereHinweis, StringComparison.Ordinal);
    }

    [Fact]
    public void The_national_response_center_is_basf_ludwigshafen_as_the_flyer_prints_it()
    {
        var nrc = Tuisinhalte.NationalResponseCenter;

        Assert.Equal("BASF SE", nrc.Name);
        Assert.Contains("Ludwigshafen", nrc.Ort, StringComparison.Ordinal);
        Assert.Contains("National Response Center", nrc.Ort, StringComparison.Ordinal);
        Assert.Equal("+49 621 6043333", nrc.Nummer);
    }

    [Fact]
    public void Every_number_passes_the_dialers_check()
    {
        Assert.All(Alle, z => Assert.True(TelUri.TryCreate(z.Nummer, out _), z.Name + ": " + z.Nummer));
    }

    [Fact]
    public void Every_number_is_international_and_appears_once()
    {
        Assert.All(Alle, z => Assert.StartsWith("+49 ", z.Nummer, StringComparison.Ordinal));
        Assert.Equal(Alle.Count(), Alle.Select(z => z.Nummer).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(Alle.Count(), Alle.Select(z => z.Name).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Every_anrufen_button_says_whom_it_calls_and_the_number()
    {
        Assert.All(Alle, z =>
        {
            Assert.StartsWith(z.Name, z.AnrufenName, StringComparison.Ordinal);
            Assert.EndsWith(z.Nummer, z.AnrufenName, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void There_are_three_stufen_numbered_in_order()
    {
        Assert.Equal(["1", "2", "3"], Tuisinhalte.Stufen.Select(s => s.Nummer));
        Assert.Equal(
            ["BERATUNG PER TELEFON", "BERATUNG AM UNFALLORT", "TECHNISCHE HILFE AM UNFALLORT"],
            Tuisinhalte.Stufen.Select(s => s.Titel));
        Assert.All(Tuisinhalte.Stufen, s => Assert.False(string.IsNullOrWhiteSpace(s.Text)));
    }

    [Fact]
    public void Every_angabe_has_its_own_label()
    {
        var labels = Tuisinhalte.Angaben.Select(Tuisinhalte.Label).ToList();

        Assert.Equal(8, labels.Count);
        Assert.All(labels, l => Assert.False(string.IsNullOrWhiteSpace(l)));
        Assert.Equal(labels.Count, labels.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void An_unknown_angabe_has_no_label()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Tuisinhalte.Label((Angabe)99));
    }

    // A Gefahrnummer can start with an X, so only the UN-Nummer and the Rückrufnummer get digits.
    [Fact]
    public void Only_the_un_nummer_and_the_rueckrufnummer_open_the_digit_keypad()
    {
        Assert.Equal(
            [Angabe.UnNummer, Angabe.Rueckruf],
            Tuisinhalte.Angaben.Where(Tuisinhalte.IsZiffern));
    }

    // The names are part of the stored keys: renaming one loses what a crew typed.
    [Fact]
    public void The_stored_names_of_the_angaben_never_change()
    {
        Assert.Equal(
            ["UnNummer", "Gefahrnummer", "Stoff", "Menge", "Austritt", "LageWetter", "Personen", "Rueckruf"],
            Enum.GetNames<Angabe>());
        Assert.Equal(["Stufen", "Anfordern", "Bereithalten"], Enum.GetNames<TuisSeite>());
    }

    [Fact]
    public void The_source_names_the_flyer_and_its_date()
    {
        Assert.Contains("VCI", Tuisinhalte.Quelle, StringComparison.Ordinal);
        Assert.Contains(Tuisinhalte.Stand, Tuisinhalte.Quelle, StringComparison.Ordinal);
    }
}
