using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public class TextSizeSectionTests
{
    private readonly InMemoryHelperSettings _settings = new();

    [Fact]
    public void Without_a_stored_choice_the_text_is_mittel_at_todays_size()
    {
        var section = new TextSizeSection(_settings);

        Assert.Equal(TextSize.Mittel, section.Selected);
        Assert.True(section.IsMittel);
        Assert.False(section.IsKlein);
        Assert.False(section.IsGross);
        Assert.Equal(1.0, section.Scale, precision: 6);
    }

    [Theory]
    [InlineData(TextSize.Klein, 0.875)]
    [InlineData(TextSize.Mittel, 1.0)]
    [InlineData(TextSize.Gross, 1.25)]
    public void Each_size_scales_the_type_by_its_factor(TextSize size, double scale) =>
        Assert.Equal(scale, TextSizeSection.ScaleOf(size), precision: 6);

    [Fact]
    public void Klein_is_smaller_and_gross_is_larger_than_mittel()
    {
        Assert.True(TextSizeSection.ScaleOf(TextSize.Klein) < TextSizeSection.ScaleOf(TextSize.Mittel));
        Assert.True(TextSizeSection.ScaleOf(TextSize.Gross) > TextSizeSection.ScaleOf(TextSize.Mittel));
    }

    [Fact]
    public void Choosing_gross_stores_it_and_a_new_section_starts_at_gross()
    {
        var section = new TextSizeSection(_settings);

        section.IsGross = true;

        Assert.Equal("Gross", _settings.Get(TextSizeSection.SettingsKey));
        var restarted = new TextSizeSection(_settings);
        Assert.Equal(TextSize.Gross, restarted.Selected);
        Assert.Equal(1.25, restarted.Scale, precision: 6);
    }

    [Fact]
    public void Choosing_a_size_tells_the_view_the_new_scale()
    {
        var section = new TextSizeSection(_settings);
        var heard = new List<string?>();
        section.PropertyChanged += (_, e) => heard.Add(e.PropertyName);

        section.IsKlein = true;

        Assert.Contains(nameof(TextSizeSection.Scale), heard);
        Assert.Contains(nameof(TextSizeSection.IsKlein), heard);
        Assert.Contains(nameof(TextSizeSection.IsMittel), heard);
    }

    [Fact]
    public void A_radio_button_writing_false_as_another_is_chosen_keeps_the_size()
    {
        var section = new TextSizeSection(_settings);
        section.IsGross = true;

        section.IsMittel = false;
        section.IsKlein = false;

        Assert.Equal(TextSize.Gross, section.Selected);
    }

    [Theory]
    [InlineData("Riesig")]
    [InlineData("7")]
    [InlineData("")]
    public void A_stored_value_no_size_claims_falls_back_to_mittel(string stored)
    {
        _settings.Set(TextSizeSection.SettingsKey, stored);

        Assert.Equal(TextSize.Mittel, new TextSizeSection(_settings).Selected);
    }

    [Fact]
    public void Einstellungen_and_the_shell_share_one_text_size_and_it_survives_the_process()
    {
        ShellViewModel Started() => new(
            [new TestModule("stoppuhr", "Stoppuhr")],
            new HelperServices(new FakeTimeProvider(), new ManualTicker(), _settings),
            new FakeLauncherIcons(),
            new FakeExternalLinks(),
            "1.2.3");
        var first = Started();
        first.Home.OpenSettingsCommand.Execute(null);
        var settings = Assert.IsType<SettingsViewModel>(first.Current);
        Assert.Same(first.TextSize, settings.TextSize);

        first.TextSize.IsKlein = true;

        Assert.Equal(TextSize.Klein, Started().TextSize.Selected);
    }

    [Fact]
    public void The_systems_font_size_multiplies_the_chosen_size()
    {
        var section = new TextSizeSection(_settings) { SystemScale = 1.3 };

        Assert.Equal(1.3, section.Scale, precision: 6);

        section.IsGross = true;

        Assert.Equal(1.25 * 1.3, section.Scale, precision: 6);
    }

    [Fact]
    public void A_new_system_font_size_tells_the_view_the_new_scale()
    {
        var section = new TextSizeSection(_settings);
        var heard = new List<string?>();
        section.PropertyChanged += (_, e) => heard.Add(e.PropertyName);

        section.SystemScale = 1.5;

        Assert.Contains(nameof(TextSizeSection.Scale), heard);
    }

    [Fact]
    public void The_systems_font_size_is_not_stored_with_the_choice()
    {
        var section = new TextSizeSection(_settings) { SystemScale = 1.5 };

        section.IsKlein = true;

        Assert.Equal("Klein", _settings.Get(TextSizeSection.SettingsKey));
        Assert.Equal(0.875, new TextSizeSection(_settings).Scale, precision: 6);
    }

    // Android's largest font size is 200 %. GROSS on top of it would leave no room for anything.
    [Fact]
    public void Both_together_stop_at_twice_todays_size()
    {
        var section = new TextSizeSection(_settings) { SystemScale = 2.0 };

        section.IsGross = true;

        Assert.Equal(TextSizeSection.MaxScale, section.Scale, precision: 6);
        Assert.Equal(2.0, TextSizeSection.MaxScale, precision: 6);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_system_font_size_that_is_no_size_counts_as_none(double nonsense)
    {
        var section = new TextSizeSection(_settings) { SystemScale = nonsense };

        Assert.Equal(1.0, section.Scale, precision: 6);
    }
}
