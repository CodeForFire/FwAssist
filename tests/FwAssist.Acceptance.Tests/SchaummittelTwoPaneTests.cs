using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.Helpers.Schaummittel;
using FwAssist.Ui.Views;

namespace FwAssist.Acceptance.Tests;

// On a tablet held sideways the results stand beside the inputs, so they are in view while the soft
// keyboard takes the lower half. The Galaxy Tab Active Pro is 1280 x 800 dp, its keyboard 288 high.
public class SchaummittelTwoPaneTests
{
    private const double Keyboard = 288;

    [AvaloniaTheory]
    [InlineData(840, 800)]
    [InlineData(1280, 800)]
    [InlineData(915, 412)]
    public void On_a_wide_window_the_results_stand_beside_the_inputs(int width, int height)
    {
        var phone = Open(width, height);

        var inputs = Place(phone, "Eingaben");
        var results = Place(phone, "Ergebnisse");

        Assert.True(results.X >= inputs.Right, $"The results start at {results.X}, the inputs end at {inputs.Right}.");
        Assert.Equal(inputs.Y, results.Y, precision: 0);
        phone.Capture($"schaummittel-{width}.png");
    }

    [AvaloniaTheory]
    [InlineData(412)]
    [InlineData(800)]
    public void On_a_narrower_window_the_results_follow_the_inputs(int width)
    {
        var phone = Open(width, 1280);

        var inputs = Place(phone, "Eingaben");
        var results = Place(phone, "Ergebnisse");

        Assert.Equal(inputs.X, results.X, precision: 0);
        Assert.Equal(inputs.Bottom + 12, results.Y, precision: 0);
        phone.Capture($"schaummittel-{width}.png");
    }

    [AvaloniaFact]
    public void The_results_are_in_view_while_typing_on_a_tablet_held_sideways()
    {
        var phone = Open(1280, 800);
        Type(phone);

        var last = Place(phone, "Results");

        Assert.True(last.Bottom <= phone.Window.Bounds.Height - Keyboard, $"The results end at {last.Bottom}.");
        phone.Capture("schaummittel-1280-typing.png");
    }

    [AvaloniaTheory]
    [InlineData(412, 915)]
    [InlineData(1280, 800)]
    public void The_buttons_give_way_to_the_form_while_the_keyboard_is_open(int width, int height)
    {
        var phone = Open(width, height);
        Assert.True(Named(phone, "ResetButton").IsEffectivelyVisible);

        Type(phone);
        Assert.False(Named(phone, "ResetButton").IsEffectivelyVisible);

        Assert.IsType<ShellView>(phone.Window.Content).MakeRoomForKeyboard(0);
        PhoneRender.Settle();
        Assert.True(Named(phone, "ResetButton").IsEffectivelyVisible);
    }

    // The last field and the last line of the working have to be reachable in panes that scroll alone.
    [AvaloniaTheory]
    [InlineData(1.3)]
    [InlineData(2.0)]
    public void At_large_text_each_pane_scrolls_to_its_end(double scale)
    {
        var phone = Open(1280, 800, scale);
        Type(phone);

        foreach (var name in new[] { "Eingaben", "Ergebnisse" })
        {
            var pane = (ScrollViewer)Named(phone, name);
            Assert.True(pane.Extent.Width <= pane.Viewport.Width + 0.5, $"{name} is cut off on the right.");
            Assert.True(Place(phone, name).Bottom <= phone.Window.Bounds.Height - Keyboard + 0.5, $"{name} reaches under the keyboard.");
            pane.ScrollToEnd();
            PhoneRender.Settle();
            Assert.Equal(pane.Extent.Height - pane.Viewport.Height, pane.Offset.Y, precision: 0);
        }

        phone.Capture($"schaummittel-1280-large-{scale * 100:0}.png");
    }

    private static PhoneRender Open(int width, int height, double scale = 1)
    {
        var phone = new PhoneRender();
        phone.Window.Width = width;
        phone.Window.Height = height;
        phone.Shell.TextSize.SystemScale = scale;
        phone.Shell.Open(SchaummittelModule.HelperId);
        var page = Assert.IsType<SchaummittelViewModel>(phone.Shell.Current);
        page.Verschaeumungszahl.Text = "75";
        page.Laenge.Text = "10";
        page.Breite.Text = "5";
        page.Hoehe.Text = "3";
        PhoneRender.Settle();
        return phone;
    }

    private static void Type(PhoneRender phone)
    {
        phone.Window.GetVisualDescendants().OfType<TextBox>().Last(t => t.IsEffectivelyVisible).Focus();
        Assert.IsType<ShellView>(phone.Window.Content).MakeRoomForKeyboard(Keyboard);
        PhoneRender.Settle();
    }

    private static Control Named(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name);

    private static Rect Place(PhoneRender phone, string name)
    {
        var control = Named(phone, name);
        var at = control.TranslatePoint(default, phone.Window)
            ?? throw new InvalidOperationException($"{name} is not in the window.");
        return new Rect(at, control.Bounds.Size);
    }
}
