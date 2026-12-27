using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public class ShellViewModelTests
{
    private readonly TestModule _stoppuhr = new("stoppuhr", "Stoppuhr");
    private readonly TestModule _other = new("other", "Anderes");

    private ShellViewModel Shell(IScreenReader? screenReader = null, IRegionPackLibrary? maps = null) => new ShellViewModel(
        [_stoppuhr, _other],
        new HelperServices(new FakeTimeProvider(), new ManualTicker(), Maps: maps, ScreenReader: screenReader),
        new FakeLauncherIcons(),
        new FakeExternalLinks(),
        "1.2.3").PastDisclaimer();

    private ShellViewModel FirstStart(IHelperSettings deviceOnly, IHelperSettings? backedUp = null) => new(
        [_stoppuhr, _other],
        new HelperServices(new FakeTimeProvider(), new ManualTicker(), backedUp, DeviceOnlySettings: deviceOnly),
        new FakeLauncherIcons(),
        new FakeExternalLinks(),
        "1.2.3");

    [Theory]
    [InlineData(false, 336)]
    [InlineData(true, 0)]
    public void The_shell_leaves_room_for_the_keyboard_only_where_the_window_does_not_shrink(bool windowShrinks, double room)
    {
        var shell = Shell();
        shell.WindowShrinksForKeyboard = windowShrinks;

        Assert.True(shell.SetKeyboardHeight(336));

        Assert.True(shell.IsKeyboardOpen);
        Assert.Equal(room, shell.KeyboardRoom, precision: 1);
    }

    [Fact]
    public void A_keyboard_that_closes_gives_its_room_back_and_says_so()
    {
        var shell = Shell();
        shell.SetKeyboardHeight(336);
        var told = new List<string?>();
        shell.PropertyChanged += (_, e) => told.Add(e.PropertyName);

        Assert.True(shell.SetKeyboardHeight(-1));

        Assert.False(shell.IsKeyboardOpen);
        Assert.Equal(0, shell.KeyboardRoom, precision: 1);
        Assert.Contains(nameof(ShellViewModel.IsKeyboardOpen), told);
    }

    [Fact]
    public void A_keyboard_height_the_shell_already_knows_is_no_change()
    {
        var shell = Shell();
        shell.SetKeyboardHeight(336);

        Assert.False(shell.SetKeyboardHeight(336.3));
        Assert.Equal(336, shell.KeyboardRoom, precision: 1);
    }

    [Fact]
    public void The_first_start_shows_the_disclaimer_and_only_the_ticked_checkbox_leads_on()
    {
        var shell = FirstStart(new InMemoryHelperSettings());
        var disclaimer = Assert.IsType<DisclaimerViewModel>(shell.Current);
        Assert.Equal(DisclaimerViewModel.PageTitle, shell.Title);
        Assert.False(shell.IsHome);
        Assert.False(shell.CanGoHome);
        Assert.False(disclaimer.AcceptCommand.CanExecute(null));

        disclaimer.IsConfirmed = true;
        Assert.True(disclaimer.AcceptCommand.CanExecute(null));
        disclaimer.AcceptCommand.Execute(null);

        Assert.True(shell.IsHome);
        Assert.Equal(ShellViewModel.HomeTitle, shell.Title);
    }

    [Fact]
    public void A_confirmed_disclaimer_is_not_shown_on_the_next_start_and_an_unconfirmed_one_is()
    {
        var stored = new InMemoryHelperSettings();
        Assert.IsType<DisclaimerViewModel>(FirstStart(stored).Current).IsConfirmed = true;

        // Ticked, but the app was closed before WEITER.
        var second = FirstStart(stored);
        Assert.False(Assert.IsType<DisclaimerViewModel>(second.Current).IsConfirmed);
        second.PastDisclaimer();

        Assert.True(FirstStart(stored).IsHome);
    }

    // Android's backup brings the settings to the new phone, but not what is kept on the device only.
    [Fact]
    public void A_phone_restored_from_the_backup_asks_for_the_disclaimer_again()
    {
        var backedUp = new InMemoryHelperSettings();
        FirstStart(new InMemoryHelperSettings(), backedUp).PastDisclaimer();
        Assert.Null(backedUp.Get(DisclaimerViewModel.SettingsKey));

        var restored = FirstStart(new InMemoryHelperSettings(), backedUp);

        Assert.IsType<DisclaimerViewModel>(restored.Current);
    }

    [Fact]
    public void A_disclaimer_confirmed_for_an_older_text_is_shown_again()
    {
        var stored = new InMemoryHelperSettings();
        stored.Set(DisclaimerViewModel.SettingsKey, "0");

        Assert.IsType<DisclaimerViewModel>(FirstStart(stored).Current);
    }

    [Fact]
    public void Neither_the_app_icon_nor_back_leads_past_the_disclaimer()
    {
        var shell = FirstStart(new InMemoryHelperSettings());

        shell.GoHome();
        Assert.IsType<DisclaimerViewModel>(shell.Current);

        Assert.False(shell.HandleSystemBack());
        Assert.IsType<DisclaimerViewModel>(shell.Current);
    }

    [Fact]
    public void A_helper_opened_by_its_own_icon_waits_for_the_disclaimer_and_then_opens_as_from_its_icon()
    {
        var shell = FirstStart(new InMemoryHelperSettings());

        shell.OpenFromLauncher("stoppuhr");
        Assert.IsType<DisclaimerViewModel>(shell.Current);
        Assert.Equal(0, _stoppuhr.Created);

        shell.PastDisclaimer();

        Assert.IsType<TestModule.Page>(shell.Current);
        Assert.Equal("Stoppuhr", shell.Title);
        Assert.True(shell.CanGoHome);
        Assert.False(shell.HandleSystemBack());
    }

    [Theory]
    [InlineData("stoppuhr", true)]
    [InlineData("removed-helper", false)]
    public void The_disclaimer_leads_to_the_overview_when_no_helper_is_waited_for(string helperId, bool thenTheAppIcon)
    {
        var shell = FirstStart(new InMemoryHelperSettings());
        shell.OpenFromLauncher(helperId);
        if (thenTheAppIcon)
        {
            shell.GoHome();
        }

        shell.PastDisclaimer();

        Assert.True(shell.IsHome);
        Assert.Equal(ShellViewModel.HomeTitle, shell.Title);
    }

    [Fact]
    public void Starts_on_the_home_screen_with_one_tile_per_helper_in_order()
    {
        var shell = Shell();

        Assert.True(shell.IsHome);
        Assert.Equal(ShellViewModel.HomeTitle, shell.Title);
        Assert.Equal(["Stoppuhr", "Anderes"], shell.Home.Groups.SelectMany(g => g.Tiles).Select(t => t.Title));
    }

    [Fact]
    public void Moving_a_helper_in_einstellungen_reorders_the_overview_at_once()
    {
        var shell = Shell();
        shell.Home.OpenSettingsCommand.Execute(null);
        var settings = Assert.IsType<SettingsViewModel>(shell.Current);
        Assert.NotNull(settings.Order);

        settings.Order.Move(settings.Order.Groups[0], 1, 0);
        shell.GoHome();

        Assert.Equal(["Anderes", "Stoppuhr"], shell.Home.Groups.SelectMany(g => g.Tiles).Select(t => t.Title));
    }

    [Fact]
    public void The_order_from_einstellungen_survives_the_process_and_the_launcher_switches_keep_the_shipped_order()
    {
        var stored = new InMemoryHelperSettings();
        ShellViewModel Started() => new ShellViewModel(
            [_stoppuhr, _other],
            new HelperServices(new FakeTimeProvider(), new ManualTicker(), stored),
            new FakeLauncherIcons(),
            new FakeExternalLinks(),
            "1.2.3").PastDisclaimer();
        var first = Started();
        first.Home.OpenSettingsCommand.Execute(null);
        var order = Assert.IsType<SettingsViewModel>(first.Current).Order;
        Assert.NotNull(order);
        order.Move(order.Groups[0], 0, 1);

        var restarted = Started();
        restarted.Home.OpenSettingsCommand.Execute(null);

        Assert.Equal(["Anderes", "Stoppuhr"], restarted.Home.Groups.SelectMany(g => g.Tiles).Select(t => t.Title));
        Assert.Equal(["Stoppuhr", "Anderes"], Assert.IsType<SettingsViewModel>(restarted.Current).LauncherIcons.Select(t => t.Title));
    }

    [Fact]
    public void The_about_page_opens_from_the_home_screen_with_the_version_and_back_returns_home()
    {
        var shell = Shell();

        shell.Home.OpenAboutCommand.Execute(null);

        var about = Assert.IsType<AboutViewModel>(shell.Current);
        Assert.Equal("1.2.3", about.VersionText);
        Assert.Equal(AboutViewModel.PageTitle, shell.Title);
        Assert.True(shell.HandleSystemBack());
        Assert.True(shell.IsHome);
    }

    [Fact]
    public void The_about_page_after_a_launcher_start_returns_home_on_back()
    {
        var shell = Shell();
        shell.OpenFromLauncher("stoppuhr");
        shell.GoHome();

        shell.Home.OpenAboutCommand.Execute(null);

        Assert.True(shell.HandleSystemBack());
        Assert.True(shell.IsHome);
    }

    [Fact]
    public void Opening_a_null_helper_id_is_refused() =>
        Assert.Throws<ArgumentNullException>(() => Shell().Open(null!));

    [Fact]
    public void Tapping_a_tile_opens_that_helper_under_its_title()
    {
        var shell = Shell();

        shell.Home.Groups[0].Tiles[0].OpenCommand.Execute(null);

        Assert.IsType<TestModule.Page>(shell.Current);
        Assert.Equal("Stoppuhr", shell.Title);
        Assert.False(shell.IsHome);
    }

    [Fact]
    public void A_helper_keeps_its_page_when_the_user_leaves_and_comes_back()
    {
        var shell = Shell();
        shell.Open("stoppuhr");
        var first = shell.Current;

        shell.GoHome();
        shell.Open("stoppuhr");

        Assert.Same(first, shell.Current);
        Assert.Equal(1, _stoppuhr.Created);
    }

    [Fact]
    public void System_back_from_a_helper_opened_on_the_home_screen_returns_home()
    {
        var shell = Shell();
        shell.Open("stoppuhr");

        Assert.True(shell.HandleSystemBack());
        Assert.True(shell.IsHome);
    }

    [Fact]
    public void System_back_on_the_home_screen_is_left_to_the_platform()
    {
        var shell = Shell();

        Assert.False(shell.HandleSystemBack());
        Assert.True(shell.IsHome);
    }

    [Fact]
    public void System_back_from_a_helper_opened_by_its_own_icon_leaves_the_app()
    {
        var shell = Shell();
        shell.OpenFromLauncher("stoppuhr");

        Assert.False(shell.HandleSystemBack());
        Assert.Equal("Stoppuhr", shell.Title);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void System_back_closes_what_a_helper_has_open_before_it_leaves_the_helper(bool byItsOwnIcon)
    {
        var shell = Shell();
        if (byItsOwnIcon)
        {
            shell.OpenFromLauncher("stoppuhr");
        }
        else
        {
            shell.Open("stoppuhr");
        }

        var page = Assert.IsType<TestModule.Page>(shell.Current);
        page.HasSomethingOpen = true;

        Assert.True(shell.HandleSystemBack());
        Assert.Same(page, shell.Current);
        Assert.False(page.HasSomethingOpen);

        Assert.Equal(!byItsOwnIcon, shell.HandleSystemBack());
        Assert.Equal(!byItsOwnIcon, shell.IsHome);
    }

    [Fact]
    public void The_arrow_goes_home_even_from_a_helper_opened_by_its_own_icon()
    {
        var shell = Shell();
        shell.OpenFromLauncher("stoppuhr");

        shell.GoHomeCommand.Execute(null);

        Assert.True(shell.IsHome);
        Assert.False(shell.HandleSystemBack());
    }

    [Fact]
    public void Opening_from_a_tile_after_a_launcher_start_makes_back_return_home_again()
    {
        var shell = Shell();
        shell.OpenFromLauncher("stoppuhr");
        shell.GoHome();

        shell.Open("other");

        Assert.True(shell.HandleSystemBack());
        Assert.True(shell.IsHome);
    }

    [Fact]
    public void An_icon_of_a_helper_that_no_longer_exists_lands_on_the_home_screen()
    {
        var shell = Shell();
        shell.Open("stoppuhr");

        shell.OpenFromLauncher("removed-helper");

        Assert.True(shell.IsHome);
    }

    [Fact]
    public void Opening_an_unknown_helper_from_a_tile_changes_nothing()
    {
        var shell = Shell();
        shell.Open("stoppuhr");
        var page = shell.Current;

        shell.Open("removed-helper");

        Assert.Same(page, shell.Current);
        Assert.Equal("Stoppuhr", shell.Title);
    }

    [Fact]
    public void Settings_open_from_the_home_screen_and_back_returns_home()
    {
        var shell = Shell();

        shell.Home.OpenSettingsCommand.Execute(null);

        Assert.IsType<SettingsViewModel>(shell.Current);
        Assert.Equal(SettingsViewModel.PageTitle, shell.Title);
        Assert.True(shell.HandleSystemBack());
        Assert.True(shell.IsHome);
    }

    [Fact]
    public void Opening_another_helper_after_a_launcher_start_makes_back_return_home()
    {
        var shell = Shell();
        shell.OpenFromLauncher("stoppuhr");

        shell.Open("other");

        Assert.True(shell.HandleSystemBack());
    }

    [Fact]
    public void Settings_after_a_launcher_start_return_home_on_back()
    {
        var shell = Shell();
        shell.OpenFromLauncher("stoppuhr");
        shell.GoHome();

        shell.Home.OpenSettingsCommand.Execute(null);

        Assert.True(shell.HandleSystemBack());
        Assert.True(shell.IsHome);
    }

    [Fact]
    public void A_helper_page_hears_when_the_user_leaves_it_and_not_when_it_is_opened_again()
    {
        var shell = Shell();
        shell.Open("stoppuhr");
        var page = Assert.IsType<TestModule.Page>(shell.Current);
        Assert.Equal(0, page.Left);

        shell.Open("stoppuhr");
        Assert.Equal(0, page.Left);

        shell.GoHome();
        Assert.Equal(1, page.Left);

        shell.Open("stoppuhr");
        shell.Open("other");
        Assert.Equal(2, page.Left);
    }

    [Fact]
    public void A_helper_page_hears_when_the_user_comes_to_it_and_not_when_it_is_only_prepared()
    {
        var shell = Shell();
        shell.Prepare("stoppuhr");
        shell.OpenFromLauncher("stoppuhr");
        var page = Assert.IsType<TestModule.Page>(shell.Current);
        Assert.Equal(1, page.Entered);

        shell.Open("stoppuhr");
        Assert.Equal(1, page.Entered);

        shell.GoHome();
        Assert.Equal(1, page.Entered);

        shell.Open("stoppuhr");
        Assert.Equal(2, page.Entered);
    }

    // A helper that needs a Kartenpaket leads to Einstellungen, where they are loaded (#129), at
    // KARTEN, and system Back takes the user back to it with the pack (#215).
    [Fact]
    public void A_helper_leads_to_the_kartenpakete_and_system_back_returns_to_it()
    {
        var reader = new FakeScreenReader();
        var shell = Shell(reader, new FakeRegionPackLibrary());
        shell.Open("stoppuhr");
        var page = shell.Current;
        Assert.NotNull(_stoppuhr.Services?.OpenMapPacks);

        _stoppuhr.Services.OpenMapPacks();

        var settings = Assert.IsType<SettingsViewModel>(shell.Current);
        Assert.Equal(SettingsPage.Karten, settings.Page);
        Assert.Equal(SettingsViewModel.PageTitle, shell.Title);
        Assert.Equal(1, Assert.IsType<TestModule.Page>(page).Left);
        Assert.Equal([ShellViewModel.MapPacksAnnouncement], reader.Said);

        Assert.True(shell.HandleSystemBack());
        Assert.Same(page, shell.Current);
        Assert.Equal("Stoppuhr", shell.Title);

        // Back from the helper then goes on as before: to the overview, it was opened there.
        Assert.True(shell.HandleSystemBack());
        Assert.True(shell.IsHome);
    }

    [Fact]
    public void The_hint_on_new_map_data_leads_from_the_overview_to_karten_and_back()
    {
        var maps = new FakeRegionPackLibrary { Catalogue = [FakeRegionPackLibrary.Pack("ffb", "Landkreis Fürstenfeldbruck", version: 2)] };
        maps.Preinstall(FakeRegionPackLibrary.Pack("ffb", "Landkreis Fürstenfeldbruck"));
        var stored = new InMemoryHelperSettings();
        stored.Set(MapPacksSection.KeepCurrentKey, bool.TrueString);
        var shell = new ShellViewModel(
            [_stoppuhr, _other],
            new HelperServices(new FakeTimeProvider(), new ManualTicker(), stored, Maps: maps),
            new FakeLauncherIcons(),
            new FakeExternalLinks(),
            "1.2.3");
        Assert.Equal(0, maps.CatalogCount);

        shell.CheckForMapUpdates();
        Assert.Equal("Neue Kartendaten für Landkreis Fürstenfeldbruck", shell.Home.Maps?.UpdateHint);

        shell.Home.OpenMapPacksCommand.Execute(null);
        Assert.Equal(SettingsPage.Karten, Assert.IsType<SettingsViewModel>(shell.Current).Page);

        Assert.True(shell.HandleSystemBack());
        Assert.True(shell.IsHome);
    }

    [Fact]
    public void Without_a_map_library_the_look_for_map_data_does_nothing()
    {
        var shell = Shell();

        shell.CheckForMapUpdates();

        Assert.Null(shell.Home.Maps);
    }

    [Fact]
    public void A_helper_opened_by_its_icon_still_leaves_the_app_after_the_way_through_the_kartenpakete()
    {
        var shell = Shell();
        shell.OpenFromLauncher("stoppuhr");
        var page = shell.Current;

        Assert.IsType<Action>(_stoppuhr.Services?.OpenMapPacks)();

        Assert.True(shell.HandleSystemBack());
        Assert.Same(page, shell.Current);
        Assert.False(shell.HandleSystemBack());
    }

    [Fact]
    public void The_arrow_goes_from_the_kartenpakete_to_the_overview_and_forgets_the_helper()
    {
        var shell = Shell();
        shell.Open("stoppuhr");
        Assert.IsType<Action>(_stoppuhr.Services?.OpenMapPacks)();

        shell.GoHome();
        shell.Home.OpenSettingsCommand.Execute(null);

        Assert.Equal(SettingsPage.Anzeige, Assert.IsType<SettingsViewModel>(shell.Current).Page);
        Assert.True(shell.HandleSystemBack());
        Assert.True(shell.IsHome);
    }

    // What ran when the process was killed runs on before its page is opened (#129).
    [Fact]
    public void A_prepared_helper_is_created_once_and_shown_later_without_leaving_the_overview()
    {
        var shell = Shell();

        shell.Prepare("stoppuhr");
        shell.Prepare("stoppuhr");
        shell.Prepare("gibt-es-nicht");

        Assert.Equal(1, _stoppuhr.Created);
        Assert.Equal(0, _other.Created);
        Assert.True(shell.IsHome);
        Assert.NotNull(_stoppuhr.Services?.OpenMapPacks);

        shell.Open("stoppuhr");

        Assert.Equal(1, _stoppuhr.Created);
        Assert.IsType<TestModule.Page>(shell.Current);
    }
}
