using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.Helpers.Stoppuhr;
using FwAssist.Ui.Views;

namespace FwAssist.Acceptance.Tests;

// Android no longer shrinks an edge-to-edge window for the soft keyboard, so the shell makes the
// room itself. On a 412 x 915 phone the keyboard takes about 336 dp (#129).
public class KeyboardRoomTests
{
    private const double Keyboard = 336;

    [AvaloniaFact]
    public void A_field_the_keyboard_would_cover_is_brought_above_it()
    {
        var (phone, shell, field) = StoppuhrWithZeitmarkenFocused();
        var keyboardTop = phone.Window.Bounds.Height - Keyboard;
        Assert.True(Bottom(field, phone) > keyboardTop, "The field must sit under the keyboard for this test to mean anything.");

        shell.MakeRoomForKeyboard(Keyboard);
        PhoneRender.Settle();

        Assert.True(Bottom(field, phone) <= keyboardTop + 0.5, $"The field ends at {Bottom(field, phone)}, the keyboard starts at {keyboardTop}.");
        Assert.True(Bottom(Named(phone, "Page"), phone) <= keyboardTop + 0.5, "The page still reaches under the keyboard.");
    }

    [AvaloniaFact]
    public void The_page_takes_the_whole_height_again_once_the_keyboard_is_gone()
    {
        var (phone, shell, _) = StoppuhrWithZeitmarkenFocused();
        var whole = Bottom(Named(phone, "Page"), phone);

        shell.MakeRoomForKeyboard(Keyboard);
        PhoneRender.Settle();
        shell.MakeRoomForKeyboard(0);
        PhoneRender.Settle();

        Assert.Equal(whole, Bottom(Named(phone, "Page"), phone), precision: 0);
    }

    private static (PhoneRender Phone, ShellView Shell, Control Field) StoppuhrWithZeitmarkenFocused()
    {
        var phone = new PhoneRender();
        phone.Shell.Open(StoppuhrModule.HelperId);
        PhoneRender.Settle();
        var eigene = phone.Window.GetVisualDescendants().OfType<RadioButton>().Single(r => r.DataContext is VorgabeOption { Label: "EIGENE" });
        eigene.IsChecked = true;
        PhoneRender.Settle();
        var field = Named(phone, "Zeitmarken");
        field.Focus();
        PhoneRender.Settle();
        return (phone, Assert.IsType<ShellView>(phone.Window.Content), field);
    }

    private static Control Named(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name);

    private static double Bottom(Control control, PhoneRender phone) =>
        control.TranslatePoint(new Point(0, control.Bounds.Height), phone.Window)?.Y
        ?? throw new InvalidOperationException($"{control.Name} is not in the window.");
}
