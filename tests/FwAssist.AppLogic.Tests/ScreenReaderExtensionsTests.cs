using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public partial class ScreenReaderExtensionsTests
{
    private readonly FakeScreenReader _reader = new();
    private readonly InMemoryHelperSettings _settings = new();

    [Fact]
    public void A_status_is_said_when_it_changes_not_when_it_is_first_there()
    {
        var page = new Page { Status = "Suche GPS-Signal …" };
        _reader.AnnounceChanges(page, nameof(Page.Status), () => page.Status);
        Assert.Empty(_reader.Said);

        page.Status = "GPS-Signal verloren.";

        Assert.Equal(["GPS-Signal verloren."], _reader.Said);
        Assert.Empty(_reader.SaidAtOnce);
    }

    [Fact]
    public void A_status_that_goes_away_is_not_said_but_is_said_again_when_it_comes_back()
    {
        var page = new Page();
        _reader.AnnounceChanges(page, nameof(Page.Status), () => page.Status);

        page.Status = "Download abgebrochen.";
        page.Status = null;
        page.Status = string.Empty;
        page.Status = "Download abgebrochen.";

        Assert.Equal(["Download abgebrochen.", "Download abgebrochen."], _reader.Said);
    }

    // Said after its question was answered, a warning would tell what no longer happens (#328).
    [Fact]
    public void A_text_that_goes_away_is_withdrawn_in_case_it_is_still_waiting()
    {
        var page = new Page();
        _reader.AnnounceChanges(page, nameof(Page.Status), () => page.Status);

        page.Status = "Wird gelöscht.";
        Assert.Empty(_reader.Withdrawn);
        page.Status = null;
        page.Status = string.Empty;

        Assert.Equal(["Wird gelöscht."], _reader.Withdrawn);
    }

    [Fact]
    public void Another_property_changing_says_nothing_and_neither_does_the_same_text_again()
    {
        var page = new Page();
        _reader.AnnounceChanges(page, nameof(Page.Status), () => page.Status);

        page.Status = "AM HYDRANTEN";
        page.Other = "x";
        page.Repeat(nameof(Page.Status));

        Assert.Equal(["AM HYDRANTEN"], _reader.Said);
    }

    [Fact]
    public void What_is_tied_to_a_moment_is_said_at_once()
    {
        var page = new Page();
        _reader.AnnounceChanges(page, nameof(Page.Status), () => page.Status, atOnce: true);

        page.Status = "01:00 – Zeitansage";

        Assert.Equal(["01:00 – Zeitansage"], _reader.SaidAtOnce);
    }

    [Fact]
    public void Without_a_screen_reader_nothing_listens()
    {
        var page = new Page();
        var asked = 0;

        ScreenReaderExtensions.AnnounceChanges(null, page, nameof(Page.Status), () =>
        {
            asked++;
            return page.Status;
        });
        page.Status = "x";
        ScreenReaderExtensions.AnnounceRechner(null, [Field("abc")], ["x"]);

        Assert.Equal(0, asked);
    }

    [Fact]
    public void A_rechner_says_its_result_line_by_line()
    {
        _reader.AnnounceRechner([Field("100")], ["Sandsäcke 16.000", "Sand 300,0 m³"]);

        Assert.Equal(["Sandsäcke 16.000. Sand 300,0 m³."], _reader.Said);
    }

    [Fact]
    public void A_rechner_with_a_wrong_field_says_what_is_wrong_with_it_instead_of_a_result()
    {
        _reader.AnnounceRechner([Field("100"), Field("abc"), Field("99999")], ["Sandsäcke 16.000"]);

        Assert.Equal(["Länge in m: Zahl eingeben. Länge in m: Von 1 bis 1.000 m möglich."], _reader.Said);
    }

    [Fact]
    public void A_rechner_with_neither_a_result_nor_an_error_says_nothing()
    {
        _reader.AnnounceRechner([Field(string.Empty)], []);

        Assert.Empty(_reader.Said);
    }

    private NumberField Field(string text) =>
        new(_settings, new NumberFieldRule("k", "Länge in m", 1m, 1000m, "Von 1 bis 1.000 m möglich.", text), () => { });

    private sealed partial class Page : ObservableObject
    {
        [ObservableProperty]
        private string? _status;

        [ObservableProperty]
        private string? _other;

        public void Repeat(string property) => OnPropertyChanged(property);
    }
}
