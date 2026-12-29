using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Map;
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
    public void Opening_einstellungen_lists_the_installed_kartenpakete_and_fetches_nothing()
    {
        var library = new FakeRegionPackLibrary { CatalogGate = new TaskCompletionSource() };
        library.Preinstall(FakeRegionPackLibrary.Pack("ffb", "Landkreis Fürstenfeldbruck"));
        var settings = new SettingsViewModel([new TestModule("stoppuhr", "Stoppuhr")], _icons, new MapPacksSection(library));

        settings.Refresh();

        var maps = Assert.IsType<MapPacksSection>(settings.Maps);
        Assert.Equal("ffb", Assert.Single(maps.Packs).Slug);
        Assert.False(maps.IsCatalogLoading);
    }

    private SettingsViewModel WithAnOldPack(FakeRegionPackLibrary library, bool? keepCurrent)
    {
        library.Preinstall(FakeRegionPackLibrary.Pack("ffb", "Landkreis Fürstenfeldbruck", version: 1));
        library.Catalogue = [FakeRegionPackLibrary.PackWithRoads("ffb", "Landkreis Fürstenfeldbruck", version: 2)];
        var stored = new InMemoryHelperSettings();
        if (keepCurrent is { } keep)
        {
            stored.Set(MapPacksSection.KeepCurrentKey, keep ? bool.TrueString : bool.FalseString);
        }

        return new SettingsViewModel([new TestModule("stoppuhr", "Stoppuhr")], _icons, new MapPacksSection(library, settings: stored));
    }

    [Fact]
    public void Choosing_karten_shows_the_update_of_a_pack_the_user_keeps_current_without_liste_laden()
    {
        var settings = WithAnOldPack(new FakeRegionPackLibrary(), keepCurrent: true);

        settings.IsKarten = true;

        Assert.Equal("1 installiert · 1 Update", settings.Maps?.Summary);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public void Choosing_karten_fetches_nothing_unless_the_user_said_yes(bool? keepCurrent)
    {
        var library = new FakeRegionPackLibrary();
        var settings = WithAnOldPack(library, keepCurrent);

        settings.IsKarten = true;
        settings.Refresh(atMapPacks: true);

        Assert.Equal("1 installiert", settings.Maps?.Summary);
        Assert.Equal(0, library.CatalogCount);
    }

    [Fact]
    public void A_helper_that_opens_karten_shows_the_update_too()
    {
        var settings = WithAnOldPack(new FakeRegionPackLibrary(), keepCurrent: true);

        settings.Refresh(atMapPacks: true);

        Assert.Equal("1 installiert · 1 Update", settings.Maps?.Summary);
    }

    // The page still stands at KARTEN from the last visit, so the tab does not change.
    [Fact]
    public void Coming_back_to_karten_after_a_failure_asks_again()
    {
        var library = new FakeRegionPackLibrary { Failure = new RegionPackException("weg") };
        var settings = WithAnOldPack(library, keepCurrent: true);
        settings.Refresh(atMapPacks: true);
        Assert.True(settings.Maps?.HasError);

        library.Failure = null;
        settings.Refresh(atMapPacks: true);

        Assert.False(settings.Maps?.HasError);
        Assert.Equal("1 installiert · 1 Update", settings.Maps?.Summary);
    }

    private SettingsViewModel Full() => new(
        [new TestModule("stoppuhr", "Stoppuhr")],
        _icons,
        new MapPacksSection(new FakeRegionPackLibrary()),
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

    // A web app has one icon on the home screen, so no helper can have its own.
    [Fact]
    public void Where_the_platform_has_no_launcher_icons_there_is_no_symbole_tab()
    {
        var settings = new SettingsViewModel(
            [new TestModule("stoppuhr", "Stoppuhr")],
            launcherIcons: null,
            textSize: new TextSizeSection(new InMemoryHelperSettings()));

        Assert.False(settings.HasSymbole);
        Assert.Empty(settings.LauncherIcons);
        Assert.Equal(SettingsPage.Anzeige, settings.Page);
        Assert.True(Full().HasSymbole);
    }

    [Fact]
    public void Status_is_a_tab_only_where_the_platform_has_a_page_for_it_and_its_button_opens_that()
    {
        var status = new FakeOfflineStatus();
        var settings = new SettingsViewModel([new TestModule("stoppuhr", "Stoppuhr")], _icons, offlineStatus: status);
        Assert.True(settings.HasStatus);
        Assert.False(settings.IsStatus);

        settings.IsStatus = true;
        Assert.Equal(SettingsPage.Status, settings.Page);
        Assert.Equal(0, status.Shown);

        settings.ShowStatusCommand.Execute(null);
        Assert.Equal(1, status.Shown);
        Assert.False(Settings().HasStatus);
    }
}
