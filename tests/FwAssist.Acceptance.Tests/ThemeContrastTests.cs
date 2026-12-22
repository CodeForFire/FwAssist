using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Helpers.Funkalphabet;
using FwAssist.Helpers.Hydranten;
using FwAssist.Helpers.Stoppuhr;

namespace FwAssist.Acceptance.Tests;

// The app is read outdoors, in daylight. What marks a control's edge has to reach 3:1 against the
// page, and text 4.5:1 against what it stands on (WCAG 1.4.11 and 1.4.3, #129). That holds in the
// light theme as in the dark one (#167).
public class ThemeContrastTests
{
    private const double NonTextMinimum = 3.0;

    private const double TextMinimum = 4.5;

    [AvaloniaTheory]
    [InlineData(AppTheme.Dunkel)]
    [InlineData(AppTheme.Hell)]
    public void A_placeholder_takes_the_muted_token_colour_and_can_be_read_on_the_field(AppTheme theme)
    {
        var (phone, field) = OpenFunkalphabet(theme);
        var placeholder = field.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_Placeholder");

        Assert.True(placeholder.IsEffectivelyVisible);
        Assert.Equal(Token(phone, "TextMutedColor"), Solid(placeholder.Foreground));
        Assert.True(placeholder.Opacity >= 0.99, $"The placeholder is drawn at {placeholder.Opacity:0.##} opacity.");
        AssertContrast(TextMinimum, Solid(placeholder.Foreground), Solid(field.Background));
    }

    [AvaloniaFact]
    public void A_placeholder_goes_away_once_something_is_typed()
    {
        var (_, field) = OpenFunkalphabet(AppTheme.Dunkel);

        field.Text = "Florian";
        PhoneRender.Settle();

        var placeholder = field.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_Placeholder");
        Assert.False(placeholder.IsEffectivelyVisible && placeholder.Opacity > 0);
    }

    [AvaloniaTheory]
    [InlineData(AppTheme.Dunkel)]
    [InlineData(AppTheme.Hell)]
    public void A_field_and_a_button_have_an_edge_that_stands_out_from_the_page(AppTheme theme)
    {
        var (phone, field) = OpenFunkalphabet(theme);
        var button = phone.Window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "ClearButton");
        var page = Token(phone, "AppBgColor");

        AssertContrast(NonTextMinimum, Solid(field.BorderBrush), page);
        AssertContrast(NonTextMinimum, Solid(button.BorderBrush), page);
    }

    [AvaloniaTheory]
    [InlineData(AppTheme.Dunkel)]
    [InlineData(AppTheme.Hell)]
    public void The_label_of_a_signal_button_can_be_read_from_the_top_of_the_button_to_the_bottom(AppTheme theme)
    {
        var phone = new PhoneRender();
        phone.Shell.Theme.Selected = theme;
        phone.Shell.Open(StoppuhrModule.HelperId);
        PhoneRender.Settle();
        var start = phone.Window.GetVisualDescendants().OfType<Button>().Single(b => b.Classes.Contains("signal") && b.IsEffectivelyVisible);

        var label = Solid(start.Foreground);
        var fill = Assert.IsAssignableFrom<IGradientBrush>(start.Background);

        Assert.All(fill.GradientStops, stop => AssertContrast(TextMinimum, label, stop.Color));
    }

    // #261: the accuracy on MEIN STANDORT, and the (i) that is a button's whole label.
    [AvaloniaTheory]
    [InlineData(AppTheme.Dunkel)]
    [InlineData(AppTheme.Hell)]
    public void The_marks_over_the_hydrantenkarte_can_be_read(AppTheme theme)
    {
        var phone = new PhoneRender();
        phone.Shell.Theme.Selected = theme;
        phone.Shell.Open(HydrantenModule.HelperId);
        PhoneRender.Settle();
        var controls = phone.Window.GetVisualDescendants().OfType<Control>().ToList();
        var badge = Assert.IsType<Border>(controls.Single(c => c.Name == "StandortBadge"));
        var quellen = controls.Single(c => c.Name == "QuellenZeigen").GetVisualDescendants().OfType<TextBlock>().Single();

        AssertContrast(TextMinimum, Solid(Assert.IsType<TextBlock>(badge.Child).Foreground), Solid(badge.Background));

        // It stands on the light day map in either theme.
        AssertContrast(TextMinimum, Solid(quellen.Foreground), Colors.White);
        Assert.Equal(FontWeight.Bold, quellen.FontWeight);
    }

    // The badge stands out over the corner of its button, which would cut it off by default.
    [AvaloniaFact]
    public void The_accuracy_on_mein_standort_is_not_cut_off_by_its_button()
    {
        var phone = new PhoneRender();
        phone.Shell.Open(HydrantenModule.HelperId);
        PhoneRender.Settle();
        var badge = phone.Window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "StandortBadge");

        var around = badge.GetVisualAncestors().TakeWhile(v => v is not StackPanel).ToList();

        Assert.Contains(around, v => v is Button { Name: "Standort" });
        Assert.DoesNotContain(around, v => v.ClipToBounds);
    }

    // Text and what it stands on, token against token: every pair a view puts together.
    [AvaloniaTheory]
    [MemberData(nameof(TextOnSurface))]
    public void Text_can_be_read_on_every_surface_it_stands_on(AppTheme theme, string text, string surface)
    {
        var phone = new PhoneRender();
        phone.Shell.Theme.Selected = theme;
        PhoneRender.Settle();

        AssertContrast(TextMinimum, Token(phone, text), Token(phone, surface));
    }

    // An edge, the focus ring and a line in a drawing are no text: 3:1 is their minimum.
    [AvaloniaTheory]
    [MemberData(nameof(MarksOnSurface))]
    public void An_edge_or_a_line_stands_out_from_every_surface_it_lies_on(AppTheme theme, string mark, string surface)
    {
        var phone = new PhoneRender();
        phone.Shell.Theme.Selected = theme;
        PhoneRender.Settle();

        AssertContrast(NonTextMinimum, Token(phone, mark), Token(phone, surface));
    }

    public static TheoryData<AppTheme, string, string> TextOnSurface()
    {
        string[] texts = ["TextPrimaryColor", "TextSecondaryColor"];
        string[] surfaces = ["AppBgColor", "AppBgColor2", "SurfaceColor", "SurfaceRaisedColor", "SurfaceTopColor", "FieldColor", "HoverColor", "PressedColor", "GhostHoverColor", "HeaderBarTopColor", "HeaderBarBottomColor"];
        (string Text, string Surface)[] others =
        [
            ("TextMutedColor", "FieldColor"),
            ("SignalColor", "AppBgColor"),
            ("SignalColor", "SignalWashColor"),
            ("ErrorColor", "AppBgColor"),
            ("ErrorColor", "SurfaceRaisedColor"),
            ("ActiveColor", "AppBgColor"),
            ("ActiveColor", "SurfaceRaisedColor"),
            ("AmberInkColor", "AmberColor"),
        ];
        var pairs = texts.SelectMany(_ => surfaces, (text, surface) => (Text: text, Surface: surface)).Concat(others);
        var data = new TheoryData<AppTheme, string, string>();
        foreach (var (theme, pair) in Themes.SelectMany(_ => pairs, (theme, pair) => (theme, pair)))
        {
            data.Add(theme, pair.Text, pair.Surface);
        }

        return data;
    }

    public static TheoryData<AppTheme, string, string> MarksOnSurface()
    {
        string[] marks = ["BorderStrongColor", "FocusColor", "SignalColor", "AmberColor", "IncomingColor", "ActiveColor"];
        string[] surfaces = ["AppBgColor", "SurfaceRaisedColor"];
        var data = new TheoryData<AppTheme, string, string>();
        foreach (var (theme, mark, surface) in Themes.SelectMany(_ => marks, (theme, mark) => (theme, mark)).SelectMany(_ => surfaces, (pair, surface) => (pair.theme, pair.mark, surface)))
        {
            data.Add(theme, mark, surface);
        }

        return data;
    }

    private static readonly AppTheme[] Themes = [AppTheme.Dunkel, AppTheme.Hell];

    private static (PhoneRender Phone, TextBox Field) OpenFunkalphabet(AppTheme theme)
    {
        var phone = new PhoneRender();
        phone.Shell.Theme.Selected = theme;
        phone.Shell.Open(FunkalphabetModule.HelperId);
        PhoneRender.Settle();
        var field = phone.Window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "Input");
        return (phone, field);
    }

    private static Color Token(PhoneRender phone, string key)
    {
        Assert.True(phone.Window.TryFindResource(key, phone.Window.ActualThemeVariant, out var value), $"The theme has no {key}.");
        return Assert.IsType<Color>(value);
    }

    private static Color Solid(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static void AssertContrast(double minimum, Color one, Color other)
    {
        var ratio = Contrast(one, other);
        Assert.True(ratio >= minimum, $"{one} on {other} is {ratio:0.00}:1, below {minimum:0.0}:1.");
    }

    // WCAG 2.2 contrast ratio. Both colours are opaque here; a translucent one would first have to be
    // laid over what is behind it.
    private static double Contrast(Color one, Color other)
    {
        Assert.Equal(byte.MaxValue, one.A);
        Assert.Equal(byte.MaxValue, other.A);
        var (lighter, darker) = (Math.Max(Luminance(one), Luminance(other)), Math.Min(Luminance(one), Luminance(other)));
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Luminance(Color colour) =>
        (0.2126 * Channel(colour.R)) + (0.7152 * Channel(colour.G)) + (0.0722 * Channel(colour.B));

    private static double Channel(byte value)
    {
        var share = value / 255.0;
        return share <= 0.03928 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
    }
}
