using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public class AbkuerzungenTests
{
    private static readonly Abkuerzung[] Liste =
    [
        new("AC", "Wechselspannung", "Zwei"),
        new("NS", "Niederspannung", "Eins", "Zwei"),
        new("PV", "Photovoltaik"),
    ];

    private readonly FakeScreenReader _screenReader = new();

    private ShellViewModel Shell() => new ShellViewModel(
        [new TestModule("elektro", "Elektro", abkuerzungen: Liste), new TestModule("other", "Anderes")],
        new HelperServices(new FakeTimeProvider(), new ManualTicker(), ScreenReader: _screenReader),
        new FakeLauncherIcons(),
        new FakeExternalLinks(),
        "1.2.3").PastDisclaimer();

    private ShellViewModel Opened()
    {
        var shell = Shell();
        shell.Open("elektro");
        shell.ToggleAbkuerzungenCommand.Execute(null);
        Assert.True(shell.IsAbkuerzungenOpen);
        return shell;
    }

    private static IEnumerable<string> Keys(ReferenzAbschnitt abschnitt) => abschnitt.Zeilen.Select(z => z.Schluessel);

    [Fact]
    public void What_is_on_the_current_tab_comes_first_and_the_rest_below_it()
    {
        var abschnitte = Abkuerzungsverzeichnis.Of(new TestModule.PageMitAbkuerzungen(Liste));

        Assert.Equal(["AUF DIESER SEITE", "AUF DEN ANDEREN SEITEN"], abschnitte.Select(a => a.Titel));
        Assert.Equal(["NS", "PV"], Keys(abschnitte[0]));
        Assert.Equal(["AC"], Keys(abschnitte[1]));
        Assert.Equal("Niederspannung", abschnitte[0].Zeilen[0].Text);
        Assert.All(abschnitte, a => Assert.False(a.HasQuelle || a.HasHinweise || a.HasZeichnung));
    }

    [Fact]
    public void A_section_without_an_abbreviation_is_left_out()
    {
        var alleHier = Abkuerzungsverzeichnis.Of(new TestModule.PageMitAbkuerzungen(Liste) { AktuelleSeite = "Zwei" });
        var keineHier = Abkuerzungsverzeichnis.Of(new TestModule.PageMitAbkuerzungen([Liste[0]]));

        Assert.Equal("AUF DIESER SEITE", Assert.Single(alleHier).Titel);
        Assert.Equal("AUF DEN ANDEREN SEITEN", Assert.Single(keineHier).Titel);
    }

    [Fact]
    public void Without_tabs_only_an_abbreviation_that_names_none_is_on_the_page()
    {
        Assert.True(Liste[2].IsAuf(null));
        Assert.False(Liste[0].IsAuf(null));
    }

    [Fact]
    public void Only_a_helper_with_abbreviations_has_the_button()
    {
        var shell = Shell();
        Assert.False(shell.HasAbkuerzungen);
        shell.ToggleAbkuerzungenCommand.Execute(null);
        Assert.False(shell.IsAbkuerzungenOpen);
        Assert.Empty(_screenReader.Said);

        shell.Open("elektro");
        Assert.True(shell.HasAbkuerzungen);

        shell.Open("other");
        Assert.False(shell.HasAbkuerzungen);
    }

    [Fact]
    public void Opening_the_list_is_announced_and_the_button_and_schliessen_close_it()
    {
        var shell = Opened();
        Assert.Equal(["Abkürzungen"], _screenReader.Said);

        shell.ToggleAbkuerzungenCommand.Execute(null);
        Assert.False(shell.IsAbkuerzungenOpen);

        shell.ToggleAbkuerzungenCommand.Execute(null);
        shell.CloseAbkuerzungenCommand.Execute(null);
        Assert.False(shell.IsAbkuerzungenOpen);
    }

    [Fact]
    public void System_back_closes_the_list_before_it_leaves_the_helper_opened_by_its_own_icon()
    {
        var shell = Shell();
        shell.OpenFromLauncher("elektro");
        shell.ToggleAbkuerzungenCommand.Execute(null);

        Assert.True(shell.HandleSystemBack());
        Assert.False(shell.IsAbkuerzungenOpen);
        Assert.Equal("Elektro", shell.Title);

        Assert.False(shell.HandleSystemBack());
    }

    [Fact]
    public void Leaving_the_helper_or_tapping_its_icon_again_closes_the_list()
    {
        var home = Opened();
        home.GoHome();
        Assert.False(home.IsAbkuerzungenOpen);

        var again = Opened();
        again.OpenFromLauncher("elektro");
        Assert.False(again.IsAbkuerzungenOpen);
    }
}
