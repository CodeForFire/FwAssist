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

    // The shell outlives the Activity. The view of a recreated one is new and has no margin yet.
    [AvaloniaFact]
    public void A_new_view_of_the_same_shell_makes_room_for_a_keyboard_already_open()
    {
        var phone = new PhoneRender();
        Assert.IsType<ShellView>(phone.Window.Content).MakeRoomForKeyboard(Keyboard);

        var recreated = new ShellView { DataContext = phone.Shell };
        phone.Window.Content = recreated;
        recreated.MakeRoomForKeyboard(Keyboard);
        PhoneRender.Settle();

        Assert.Equal(phone.Window.Bounds.Height - Keyboard, Bottom(Named(phone, "Page"), phone), precision: 0);
    }

    // Before Android 15 the window ends where the keyboard begins. Taking the keyboard off the page
    // as well left a tablet held sideways a form two pixels high.
    [AvaloniaFact]
    public void A_window_that_shrinks_for_the_keyboard_is_not_shortened_a_second_time()
    {
        var (phone, shell, _) = StoppuhrWithZeitmarkenFocused();
        phone.Shell.WindowShrinksForKeyboard = true;

        shell.MakeRoomForKeyboard(Keyboard);
        phone.Window.Height -= Keyboard;
        PhoneRender.Settle();

        Assert.Equal(phone.Window.Bounds.Height, Bottom(Named(phone, "Page"), phone), precision: 0);
    }

    // Android tells of the keyboard before or after it shrinks the window, depending on its version.
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_field_stays_visible_in_a_window_that_shrinks_for_the_keyboard(bool toldFirst)
    {
        var (phone, shell, field) = StoppuhrWithZeitmarkenFocused();
        phone.Shell.WindowShrinksForKeyboard = true;

        if (toldFirst)
        {
            shell.MakeRoomForKeyboard(Keyboard);
            PhoneRender.Settle();
        }

        phone.Window.Height -= Keyboard;
        PhoneRender.Settle();
        shell.MakeRoomForKeyboard(Keyboard);
        PhoneRender.Settle();

        var form = field.GetVisualAncestors().OfType<ScrollViewer>().First();
        Assert.True(Top(field, phone) >= Top(form, phone) - 0.5, $"The field starts at {Top(field, phone)}, the form at {Top(form, phone)}.");
        Assert.True(Bottom(field, phone) <= phone.Window.Bounds.Height + 0.5, $"The field ends at {Bottom(field, phone)}, the window at {phone.Window.Bounds.Height}.");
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

    private static double Top(Control control, PhoneRender phone) => Y(control, 0, phone);

    private static double Bottom(Control control, PhoneRender phone) => Y(control, control.Bounds.Height, phone);

    private static double Y(Control control, double offset, PhoneRender phone) =>
        control.TranslatePoint(new Point(0, offset), phone.Window)?.Y
        ?? throw new InvalidOperationException($"{control.Name} is not in the window.");
}
