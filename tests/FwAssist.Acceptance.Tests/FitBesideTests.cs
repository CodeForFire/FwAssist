using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using FwAssist.Ui.Controls;

namespace FwAssist.Acceptance.Tests;

// A tile's icon and a row's switch stay beside their text while its longest word fits there, and
// go above or below it once it does not (#252).
public class FitBesideTests
{
    [AvaloniaFact]
    public void Beside_while_the_longest_word_fits_and_the_text_takes_the_rest()
    {
        var (panel, icon, text) = Show("Kurz und gut", 400);

        Assert.True(panel.IsBeside);
        Assert.Equal(0, icon.Bounds.X, precision: 1);
        Assert.Equal(icon.Bounds.Width + 16, text.Bounds.X, precision: 1);
        Assert.Equal(400 - icon.Bounds.Width - 16, text.Bounds.Width, precision: 1);
    }

    [AvaloniaFact]
    public void Above_the_text_once_a_word_no_longer_fits_beside_it()
    {
        var (panel, icon, text) = Show("Buchstabieralphabetbuchstabieralphabet", 220);

        Assert.False(panel.IsBeside);
        Assert.Equal(0, text.Bounds.X, precision: 1);
        Assert.Equal(220, text.Bounds.Width, precision: 1);
        Assert.Equal(icon.Bounds.Bottom + 16, text.Bounds.Y, precision: 1);
    }

    [AvaloniaFact]
    public void A_switch_after_the_text_goes_below_it()
    {
        var text = new TextBlock { Text = "Buchstabieralphabetbuchstabieralphabet", TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        var toggle = new Border { Width = 52, Height = 32, HorizontalAlignment = HorizontalAlignment.Right };
        var panel = new FitBeside { TextFirst = true, Children = { text, toggle } };
        var window = new Window { Content = panel, Width = 220, Height = 400 };
        window.Show();
        PhoneRender.Settle();

        Assert.False(panel.IsBeside);
        Assert.Equal(0, text.Bounds.Y, precision: 1);
        Assert.True(toggle.Bounds.Y >= text.Bounds.Bottom - 0.5, "The switch is not below the text.");
        Assert.Equal(220 - 52, toggle.Bounds.X, precision: 1);
    }

    private static (FitBeside Panel, Border Icon, TextBlock Text) Show(string label, double width)
    {
        var icon = new Border { Width = 32, Height = 32, HorizontalAlignment = HorizontalAlignment.Left };
        var text = new TextBlock { Text = label, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        var panel = new FitBeside { Spacing = 16, Children = { icon, text } };
        var window = new Window { Content = panel, Width = width, Height = 400 };
        window.Show();
        PhoneRender.Settle();
        return (panel, icon, text);
    }
}
