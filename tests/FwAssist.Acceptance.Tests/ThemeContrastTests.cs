using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using FwAssist.Helpers.Funkalphabet;
using FwAssist.Helpers.Stoppuhr;

namespace FwAssist.Acceptance.Tests;

// The app is read outdoors, in daylight. What marks a control's edge has to reach 3:1 against the
// page, and text 4.5:1 against what it stands on (WCAG 1.4.11 and 1.4.3, #129).
public class ThemeContrastTests
{
    private const double NonTextMinimum = 3.0;

    private const double TextMinimum = 4.5;

    [AvaloniaFact]
    public void A_placeholder_takes_the_muted_token_colour_and_can_be_read_on_the_field()
    {
        var (phone, field) = OpenFunkalphabet();
        var placeholder = field.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_Placeholder");

        Assert.True(placeholder.IsEffectivelyVisible);
        Assert.Equal(Token(phone, "TextMutedColor"), Solid(placeholder.Foreground));
        Assert.True(placeholder.Opacity >= 0.99, $"The placeholder is drawn at {placeholder.Opacity:0.##} opacity.");
        AssertContrast(TextMinimum, Solid(placeholder.Foreground), Solid(field.Background));
    }

    [AvaloniaFact]
    public void A_placeholder_goes_away_once_something_is_typed()
    {
        var (_, field) = OpenFunkalphabet();

        field.Text = "Florian";
        PhoneRender.Settle();

        var placeholder = field.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_Placeholder");
        Assert.False(placeholder.IsEffectivelyVisible && placeholder.Opacity > 0);
    }

    [AvaloniaFact]
    public void A_field_and_a_button_have_an_edge_that_stands_out_from_the_page()
    {
        var (phone, field) = OpenFunkalphabet();
        var button = phone.Window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "ClearButton");
        var page = Token(phone, "AppBgColor");

        AssertContrast(NonTextMinimum, Solid(field.BorderBrush), page);
        AssertContrast(NonTextMinimum, Solid(button.BorderBrush), page);
    }

    [AvaloniaFact]
    public void The_label_of_a_signal_button_can_be_read_from_the_top_of_the_button_to_the_bottom()
    {
        var phone = new PhoneRender();
        phone.Shell.Open(StoppuhrModule.HelperId);
        PhoneRender.Settle();
        var start = phone.Window.GetVisualDescendants().OfType<Button>().Single(b => b.Classes.Contains("signal") && b.IsEffectivelyVisible);

        var label = Solid(start.Foreground);
        var fill = Assert.IsAssignableFrom<IGradientBrush>(start.Background);

        Assert.All(fill.GradientStops, stop => AssertContrast(TextMinimum, label, stop.Color));
    }

    private static (PhoneRender Phone, TextBox Field) OpenFunkalphabet()
    {
        var phone = new PhoneRender();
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
