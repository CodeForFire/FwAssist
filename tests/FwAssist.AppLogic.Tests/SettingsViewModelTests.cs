using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public class SettingsViewModelTests
{
    private readonly FakeLauncherIcons _icons = new();

    private SettingsViewModel Settings() => new([new TestModule("stoppuhr", "Stoppuhr")], _icons);

    [Fact]
    public void Each_helper_gets_a_switch_showing_whether_its_icon_is_on_the_launcher()
    {
        _icons.ChangeOutside("stoppuhr", false);

        var toggle = Assert.Single(Settings().LauncherIcons);

        Assert.Equal("Stoppuhr", toggle.Title);
        Assert.False(toggle.IsEnabled);
    }

    [Fact]
    public void Switching_off_hides_the_icon_and_switching_on_shows_it_again()
    {
        var toggle = Settings().LauncherIcons[0];

        toggle.IsEnabled = false;
        Assert.False(_icons.IsEnabled("stoppuhr"));

        toggle.IsEnabled = true;
        Assert.True(_icons.IsEnabled("stoppuhr"));
    }

    [Fact]
    public void A_refused_switch_springs_back_and_says_why()
    {
        var settings = Settings();
        var toggle = settings.LauncherIcons[0];
        _icons.Refuse = true;

        toggle.IsEnabled = false;

        Assert.True(toggle.IsEnabled);
        Assert.Equal("Das Symbol für Stoppuhr konnte nicht geändert werden.", settings.Error);
    }

    [Fact]
    public void A_switch_that_takes_clears_the_last_error()
    {
        var settings = Settings();
        var toggle = settings.LauncherIcons[0];
        _icons.Refuse = true;
        toggle.IsEnabled = false;
        _icons.Refuse = false;

        toggle.IsEnabled = false;

        Assert.Null(settings.Error);
        Assert.False(_icons.IsEnabled("stoppuhr"));
    }

    [Fact]
    public void Refresh_picks_up_a_change_made_outside_the_app_and_clears_the_error()
    {
        var settings = Settings();
        settings.Error = "alt";
        _icons.ChangeOutside("stoppuhr", false);

        settings.Refresh();

        Assert.False(settings.LauncherIcons[0].IsEnabled);
        Assert.Null(settings.Error);
    }

    [Fact]
    public void Refresh_only_reads_and_never_writes_an_icon_back()
    {
        var settings = Settings();
        _icons.ChangeOutside("stoppuhr", false);

        settings.Refresh();

        Assert.Equal(0, _icons.Writes);
    }

    [Fact]
    public void Without_a_map_library_there_is_no_kartenpakete_section() =>
        Assert.Null(Settings().Maps);

    [Fact]
    public void With_a_map_library_the_kartenpakete_list_the_installed_packs_and_fetch_nothing()
    {
        var library = new FakeRegionPackLibrary { CatalogGate = new TaskCompletionSource() };
        library.Preinstall(FakeRegionPackLibrary.Pack("ffb", "Landkreis Fürstenfeldbruck"));
        var settings = new SettingsViewModel([new TestModule("stoppuhr", "Stoppuhr")], _icons, library);

        settings.Refresh();

        var maps = Assert.IsType<MapPacksSection>(settings.Maps);
        Assert.Equal("ffb", Assert.Single(maps.Packs).Slug);
        Assert.False(maps.IsCatalogLoading);
    }

    private SettingsViewModel Full() => new(
        [new TestModule("stoppuhr", "Stoppuhr")],
        _icons,
        new FakeRegionPackLibrary(),
        new HelperOrderSection([new TestModule("stoppuhr", "Stoppuhr")], new InMemoryHelperSettings(), _ => { }),
        new TextSizeSection(new InMemoryHelperSettings()),
        theme: new ThemeSection(new InMemoryHelperSettings()));

    [Fact]
    public void The_page_opens_at_anzeige_and_shows_every_tab_whose_section_it_has()
    {
        var settings = Full();

        Assert.Equal(SettingsPage.Anzeige, settings.Page);
        Assert.True(settings.IsAnzeige);
        Assert.True(settings.HasAnzeige);
        Assert.True(settings.HasUebersicht);
        Assert.True(settings.HasKarten);
    }

    [Fact]
    public void Choosing_a_tab_shows_that_one_alone()
    {
        var settings = Full();

        settings.IsSymbole = true;

        Assert.Equal(SettingsPage.Symbole, settings.Page);
        Assert.Equal([false, false, true, false], [settings.IsAnzeige, settings.IsUebersicht, settings.IsSymbole, settings.IsKarten]);
    }

    // A RadioButton writes false into the tab it leaves; that must not take the user anywhere.
    [Fact]
    public void Leaving_a_tab_by_writing_false_changes_nothing()
    {
        var settings = Full();
        settings.IsUebersicht = true;

        settings.IsAnzeige = false;
        settings.IsUebersicht = false;

        Assert.Equal(SettingsPage.Uebersicht, settings.Page);
    }

    [Fact]
    public void A_helper_that_needs_a_kartenpaket_opens_the_page_at_karten()
    {
        var settings = Full();

        settings.Refresh(atMapPacks: true);

        Assert.Equal(SettingsPage.Karten, settings.Page);
    }

    [Fact]
    public void Every_visit_starts_at_the_first_tab_again()
    {
        var settings = Full();
        settings.IsSymbole = true;

        settings.Refresh();

        Assert.Equal(SettingsPage.Anzeige, settings.Page);
    }

    [Fact]
    public void Without_sections_only_symbole_is_shown_and_the_page_opens_there_even_when_sent_for_kartenpakete()
    {
        var settings = Settings();

        settings.Refresh(atMapPacks: true);

        Assert.False(settings.HasAnzeige);
        Assert.False(settings.HasUebersicht);
        Assert.False(settings.HasKarten);
        Assert.Equal(SettingsPage.Symbole, settings.Page);
    }
}
