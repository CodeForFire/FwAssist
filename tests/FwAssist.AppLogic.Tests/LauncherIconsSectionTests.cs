using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public class LauncherIconsSectionTests
{
    private readonly FakeLauncherIcons _icons = new();
    private readonly InMemoryHelperSettings _settings = new();
    private readonly List<IHelperModule> _modules =
    [
        new TestModule("stoppuhr", "Stoppuhr"),
        new TestModule("sandsack", "Sandsack"),
        new TestModule("zmz", "ZMZ"),
    ];

    private LauncherIconsSection Section() => new(_modules, _icons, _settings);

    [Fact]
    public void Both_switches_start_on_as_the_app_has_always_been()
    {
        var section = Section();

        Assert.True(section.ShowsIcons);
        Assert.True(section.NewHelpersGetIcon);
    }

    [Fact]
    public void Turning_every_icon_off_takes_each_one_off_the_launcher()
    {
        var section = Section();

        section.ShowsIcons = false;

        Assert.All(_modules, m => Assert.False(_icons.IsEnabled(m.Id)));
        Assert.False(Section().ShowsIcons);
        Assert.Null(section.Error);
    }

    [Fact]
    public void Turning_them_on_again_puts_back_exactly_the_icons_that_were_on()
    {
        _icons.ChangeOutside("sandsack", false);
        var section = Section();
        section.ShowsIcons = false;

        section.ShowsIcons = true;

        Assert.True(_icons.IsEnabled("stoppuhr"));
        Assert.False(_icons.IsEnabled("sandsack"));
        Assert.True(_icons.IsEnabled("zmz"));
        Assert.True(Section().ShowsIcons);
    }

    [Fact]
    public void Which_icons_come_back_survives_the_process_being_killed()
    {
        _icons.ChangeOutside("zmz", false);
        Section().ShowsIcons = false;

        Section().ShowsIcons = true;

        Assert.True(_icons.IsEnabled("stoppuhr"));
        Assert.False(_icons.IsEnabled("zmz"));
    }

    [Fact]
    public void A_refused_icon_says_so_and_the_next_switch_that_takes_clears_it()
    {
        var section = Section();
        _icons.Refuse = true;

        section.ShowsIcons = false;
        Assert.Equal(LauncherIconsSection.FailureText, section.Error);

        _icons.Refuse = false;
        section.ShowsIcons = true;
        Assert.Null(section.Error);
    }

    [Fact]
    public void The_choice_for_new_helpers_is_kept()
    {
        Section().NewHelpersGetIcon = false;

        Assert.False(Section().NewHelpersGetIcon);
        Assert.Equal(0, _icons.Writes);
    }

    [Fact]
    public void The_first_start_takes_every_helper_as_known_and_changes_no_icon()
    {
        Section().NewHelpersGetIcon = false;

        LauncherIconsSection.ApplyAtStart(_modules, _icons, _settings);

        Assert.Equal(0, _icons.Writes);
        Assert.Equal("stoppuhr,sandsack,zmz", _settings.Get(LauncherIconsSection.KnownKey));
    }

    [Fact]
    public void A_helper_an_update_brings_starts_without_an_icon_when_new_helpers_get_none()
    {
        LauncherIconsSection.ApplyAtStart(_modules, _icons, _settings);
        Section().NewHelpersGetIcon = false;
        _modules.Add(new TestModule("tuis", "TUIS"));

        LauncherIconsSection.ApplyAtStart(_modules, _icons, _settings);

        Assert.False(_icons.IsEnabled("tuis"));
        Assert.True(_icons.IsEnabled("stoppuhr"));
        Assert.Equal(1, _icons.Writes);
    }

    [Fact]
    public void A_helper_an_update_brings_keeps_its_icon_when_new_helpers_get_one()
    {
        LauncherIconsSection.ApplyAtStart(_modules, _icons, _settings);
        _modules.Add(new TestModule("tuis", "TUIS"));

        LauncherIconsSection.ApplyAtStart(_modules, _icons, _settings);

        Assert.True(_icons.IsEnabled("tuis"));
        Assert.Equal(0, _icons.Writes);
    }

    [Fact]
    public void With_every_icon_off_a_new_helper_gets_none_now_and_its_icon_when_they_are_turned_on()
    {
        LauncherIconsSection.ApplyAtStart(_modules, _icons, _settings);
        Section().ShowsIcons = false;
        _modules.Add(new TestModule("tuis", "TUIS"));

        LauncherIconsSection.ApplyAtStart(_modules, _icons, _settings);
        Assert.False(_icons.IsEnabled("tuis"));

        Section().ShowsIcons = true;
        Assert.True(_icons.IsEnabled("tuis"));
        Assert.True(_icons.IsEnabled("stoppuhr"));
    }

    [Fact]
    public void With_every_icon_off_and_new_helpers_without_one_a_new_helper_stays_off_after_turning_them_on()
    {
        LauncherIconsSection.ApplyAtStart(_modules, _icons, _settings);
        var section = Section();
        section.NewHelpersGetIcon = false;
        section.ShowsIcons = false;
        _modules.Add(new TestModule("tuis", "TUIS"));

        LauncherIconsSection.ApplyAtStart(_modules, _icons, _settings);
        Section().ShowsIcons = true;

        Assert.False(_icons.IsEnabled("tuis"));
        Assert.True(_icons.IsEnabled("stoppuhr"));
    }

    // The settings come back from the backup onto a new phone, where every icon is on again.
    [Fact]
    public void With_every_icon_off_none_comes_back_on_a_new_phone()
    {
        LauncherIconsSection.ApplyAtStart(_modules, _icons, _settings);
        Section().ShowsIcons = false;
        var newPhone = new FakeLauncherIcons();

        LauncherIconsSection.ApplyAtStart(_modules, newPhone, _settings);

        Assert.All(_modules, m => Assert.False(newPhone.IsEnabled(m.Id)));
    }

    [Fact]
    public void Einstellungen_hides_the_helpers_while_every_icon_is_off_and_shows_their_state_again()
    {
        var section = Section();
        var settings = new SettingsViewModel(_modules, _icons, icons: section);
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        section.ShowsIcons = false;

        Assert.False(settings.ShowsHelperIcons);
        Assert.Contains(nameof(SettingsViewModel.ShowsHelperIcons), changed);
        Assert.All(settings.LauncherIcons, t => Assert.False(t.IsEnabled));

        section.ShowsIcons = true;

        Assert.True(settings.ShowsHelperIcons);
        Assert.All(settings.LauncherIcons, t => Assert.True(t.IsEnabled));
    }

    [Fact]
    public void Without_the_section_einstellungen_lists_the_helpers() =>
        Assert.True(new SettingsViewModel(_modules, _icons).ShowsHelperIcons);
}
