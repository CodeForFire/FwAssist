using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.AppLogic.Tests;

public class ThemeSectionTests
{
    private readonly InMemoryHelperSettings _settings = new();

    [Fact]
    public void Without_a_stored_choice_the_app_follows_the_phone()
    {
        var section = new ThemeSection(_settings);

        Assert.Equal(AppTheme.System, section.Selected);
        Assert.True(section.IsSystem);
        Assert.False(section.IsHell);
        Assert.False(section.IsDunkel);
    }

    [Fact]
    public void Choosing_hell_stores_it_and_a_new_section_starts_at_hell()
    {
        var section = new ThemeSection(_settings);

        section.IsHell = true;

        Assert.Equal("Hell", _settings.Get(ThemeSection.SettingsKey));
        Assert.Equal(AppTheme.Hell, new ThemeSection(_settings).Selected);
    }

    [Fact]
    public void The_radio_button_that_loses_the_choice_does_not_change_it()
    {
        var section = new ThemeSection(_settings) { IsDunkel = true };

        section.IsHell = false;

        Assert.Equal(AppTheme.Dunkel, section.Selected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Rosa")]
    [InlineData("7")]
    public void A_stored_value_that_is_no_theme_counts_as_none(string stored)
    {
        _settings.Set(ThemeSection.SettingsKey, stored);

        Assert.Equal(AppTheme.System, new ThemeSection(_settings).Selected);
    }

    [Fact]
    public void A_change_is_announced_for_each_choice_it_touches()
    {
        var section = new ThemeSection(_settings);
        var changed = new List<string?>();
        section.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        section.Selected = AppTheme.Dunkel;

        Assert.Contains(nameof(ThemeSection.Selected), changed);
        Assert.Contains(nameof(ThemeSection.IsSystem), changed);
        Assert.Contains(nameof(ThemeSection.IsHell), changed);
        Assert.Contains(nameof(ThemeSection.IsDunkel), changed);
    }
}
