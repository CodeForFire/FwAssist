using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Helpers.Funkalphabet;
using FwAssist.Ui.Theme;

namespace FwAssist.Acceptance.Tests;

// DARSTELLUNG in Einstellungen: light, dark, or as the phone is set (#167).
public partial class LightThemeTests
{
    [AvaloniaFact]
    public void Choosing_hell_turns_the_open_page_light_and_dunkel_turns_it_dark_again()
    {
        var phone = new PhoneRender();
        phone.Shell.Theme.Selected = AppTheme.Dunkel;
        phone.Shell.Open(FunkalphabetModule.HelperId);
        PhoneRender.Settle();
        var field = phone.Window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "Input");
        var dark = Solid(field.Background);

        phone.Shell.Theme.Selected = AppTheme.Hell;
        PhoneRender.Settle();

        Assert.Equal(ThemeVariant.Light, phone.Window.ActualThemeVariant);
        Assert.Equal(Token(phone, "FieldColor"), Solid(field.Background));
        Assert.NotEqual(dark, Solid(field.Background));

        phone.Shell.Theme.Selected = AppTheme.Dunkel;
        PhoneRender.Settle();

        Assert.Equal(ThemeVariant.Dark, phone.Window.ActualThemeVariant);
        Assert.Equal(dark, Solid(field.Background));
    }

    [AvaloniaFact]
    public void System_leaves_the_choice_to_the_phone()
    {
        var phone = new PhoneRender();

        phone.Shell.Theme.Selected = AppTheme.System;
        PhoneRender.Settle();

        Assert.Equal(ThemeVariant.Default, phone.Window.RequestedThemeVariant);
    }

    [AvaloniaFact]
    public void Einstellungen_offers_the_three_choices_and_shows_the_chosen_one()
    {
        var phone = new PhoneRender();
        phone.Shell.Home.OpenSettingsCommand.Execute(null);
        PhoneRender.Settle();

        var hell = Radio(phone, "ThemeHell");
        hell.IsChecked = true;
        PhoneRender.Settle();

        Assert.Equal(AppTheme.Hell, phone.Shell.Theme.Selected);
        Assert.False(Radio(phone, "ThemeDunkel").IsChecked);
        Assert.False(Radio(phone, "ThemeSystem").IsChecked);
        Assert.Equal(ThemeVariant.Light, phone.Window.ActualThemeVariant);
    }

    [Fact]
    public void Each_choice_asks_avalonia_for_its_variant()
    {
        Assert.Equal(ThemeVariant.Default, ThemeChoice.VariantOf(AppTheme.System));
        Assert.Equal(ThemeVariant.Light, ThemeChoice.VariantOf(AppTheme.Hell));
        Assert.Equal(ThemeVariant.Dark, ThemeChoice.VariantOf(AppTheme.Dunkel));
    }

    // A key in one palette only would fall through to nothing in the other theme.
    [AvaloniaFact]
    public void The_light_and_the_dark_palette_hold_the_same_keys()
    {
        var dark = Palette("Dark");
        var light = Palette("Light");

        Assert.Equal(dark.Keys.Select(k => $"{k}: {dark[k]?.GetType().Name}").Order(StringComparer.Ordinal), light.Keys.Select(k => $"{k}: {light[k]?.GetType().Name}").Order(StringComparer.Ordinal));
    }

    // StaticResource is read once, when the view is built: such a colour would stay as it was
    // while everything around it changes with DARSTELLUNG.
    [Fact]
    public void No_view_takes_a_theme_colour_through_StaticResource()
    {
        var root = RepositoryRoot();
        var offenders = Directory
            .EnumerateFiles(Path.Join(root, "src"), "*.axaml", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !Path.GetFileName(file).StartsWith("Palette.", StringComparison.Ordinal))
            .SelectMany(file => File.ReadLines(file).Select((line, index) => (File: file, Line: index + 1, Text: line)))
            .Where(line => StaticThemeColour().Matches(line.Text).Any(match => PaletteKeys.Value.Contains(match.Groups[1].Value)))
            .Select(line => $"{Path.GetRelativePath(root, line.File)}:{line.Line}")
            .ToList();

        Assert.Empty(offenders);
    }

    // What Android shows before the first frame is the page's own colour, on a light phone and
    // on a dark one, so the start does not flash a second colour.
    [AvaloniaTheory]
    [InlineData("Light", "values")]
    [InlineData("Dark", "values-night")]
    public void The_splash_screen_has_the_colour_of_the_page(string theme, string folder)
    {
        var colours = File.ReadAllText(Path.Join(RepositoryRoot(), "src", "FwAssist.App.Android", "Resources", folder, "colors.xml"));
        var page = Assert.IsType<Color>(Palette(theme)["AppBgColor"]);

        Assert.Contains($"<color name=\"app_background\">#{page.R:X2}{page.G:X2}{page.B:X2}</color>", colours, StringComparison.Ordinal);
    }

    // The helpers' launcher icons and the QR scanner's bars have the dark page's colour on every
    // phone. Android cannot read the palette, so colors.xml repeats it.
    [AvaloniaTheory]
    [InlineData("icon_dark", "")]
    [InlineData("scan_bar", "E6")]
    public void The_dark_colours_android_draws_itself_are_the_dark_pages(string name, string alpha)
    {
        var colours = File.ReadAllText(Path.Join(RepositoryRoot(), "src", "FwAssist.App.Android", "Resources", "values", "colors.xml"));
        var page = Assert.IsType<Color>(Palette("Dark")["AppBgColor"]);

        Assert.Contains($"<color name=\"{name}\">#{alpha}{page.R:X2}{page.G:X2}{page.B:X2}</color>", colours, StringComparison.Ordinal);
    }

    private static readonly Lazy<HashSet<string>> PaletteKeys = new(() =>
        KeyDeclaration().Matches(File.ReadAllText(Path.Join(RepositoryRoot(), "src", "FwAssist.Ui", "Theme", "Palette.Dark.axaml")))
            .Select(match => match.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal));

    [GeneratedRegex("""\{StaticResource (\w+)\}""")]
    private static partial Regex StaticThemeColour();

    [GeneratedRegex("x:Key=\"([A-Za-z0-9]+)\"")]
    private static partial Regex KeyDeclaration();

    private static ResourceDictionary Palette(string theme) =>
        Assert.IsType<ResourceDictionary>(AvaloniaXamlLoader.Load(new Uri($"avares://FwAssist.Ui/Theme/Palette.{theme}.axaml")));

    private static RadioButton Radio(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<RadioButton>().Single(r => r.Name == name);

    private static Color Solid(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static Color Token(PhoneRender phone, string key)
    {
        Assert.True(phone.Window.TryFindResource(key, phone.Window.ActualThemeVariant, out var value), $"The theme has no {key}.");
        return Assert.IsType<Color>(value);
    }

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Join(dir.FullName, "FwAssist.Host.slnf")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("The repository root was not found above the test binaries.");
    }
}
