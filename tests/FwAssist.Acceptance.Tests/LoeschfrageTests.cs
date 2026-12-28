using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using FwAssist.Core.Map;
using FwAssist.Helpers.Wasserfoerderung;

namespace FwAssist.Acceptance.Tests;

// AUFZEICHNUNG LÖSCHEN and STRECKE LÖSCHEN are far down a long page, with only the calculation below
// them (#325), and the question that takes the button's place is taller than it: it opened below the
// visible part of the page (#312).
public class LoeschfrageTests
{
    private static readonly GeoPoint Wasserentnahme = new(48.1735, 11.2555);
    private static readonly GeoPoint Wasserabgabe = new(48.1815, 11.2495);

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_question_before_deleting_a_strecke_is_visible_as_a_whole(bool abfahren)
    {
        var phone = OpenAbschnitte(abfahren, fontScale: 1);
        phone.Capture($"loeschfrage-{(abfahren ? "abfahren" : "planen")}-0.png");

        Tap(phone, "Loeschen");
        phone.Capture($"loeschfrage-{(abfahren ? "abfahren" : "planen")}-1.png");

        AssertInView(phone, "Loeschfrage");
        Assert.True(Visible(phone, "Behalten").IsFocused, "A stray Enter must not delete the Strecke.");
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Both_answers_are_visible_at_the_largest_text(bool abfahren)
    {
        // On a low window the question is taller than what is left for the page.
        var phone = OpenAbschnitte(abfahren, fontScale: 2, height: 400);
        Tap(phone, "Loeschen");
        phone.Capture($"loeschfrage-{(abfahren ? "abfahren" : "planen")}-gross.png");

        var frage = Visible(phone, "Loeschfrage");
        Assert.True(frage.Bounds.Height > Scroller(frage).Viewport.Height, "The question must not fit for this test to mean anything.");
        AssertInView(phone, "Behalten");
        AssertInView(phone, "WirklichLoeschen");
        Assert.True(Visible(phone, "Behalten").IsFocused);
    }

    [AvaloniaTheory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Behalten_and_system_back_close_the_question_and_keep_the_strecke(bool abfahren, bool back)
    {
        var phone = OpenAbschnitte(abfahren, fontScale: 1);
        Tap(phone, "Loeschen");

        if (back)
        {
            Assert.True(phone.Shell.HandleSystemBack());
            PhoneRender.Settle();
        }
        else
        {
            Tap(phone, "Behalten");
        }

        // The button is back, on the same page, and the Strecke is still there.
        Assert.True(Visible(phone, "Loeschen").IsEffectivelyVisible);
        var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
        Assert.NotNull(abfahren ? page.Abfahren.Strecke.Plan : page.Planen.Strecke.Plan);
    }

    // The page behind the other tab is only hidden, the one behind the overview is built anew.
    [AvaloniaTheory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void An_open_question_is_shown_again_on_the_way_back_to_it(bool abfahren, bool overTheOtherTab)
    {
        var phone = OpenAbschnitte(abfahren, fontScale: 1);
        Tap(phone, "Loeschen");
        if (overTheOtherTab)
        {
            var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
            Scroller(Visible(phone, "Loeschfrage")).ScrollToHome();
            SwitchTo(page, abfahren: !abfahren);
            SwitchTo(page, abfahren);
        }
        else
        {
            phone.Shell.GoHome();
            PhoneRender.Settle();
            phone.Shell.Open(WasserfoerderungModule.HelperId);
            PhoneRender.Settle();
        }

        AssertInView(phone, "Loeschfrage");
        Assert.True(Visible(phone, "Behalten").IsFocused);
    }

    private static void SwitchTo(WasserfoerderungViewModel page, bool abfahren)
    {
        if (abfahren)
        {
            page.IsAbfahren = true;
        }
        else
        {
            page.IsPlanen = true;
        }

        PhoneRender.Settle();
    }

    private static PhoneRender OpenAbschnitte(bool abfahren, double fontScale, double? height = null)
    {
        var phone = new PhoneRender();
        phone.Window.Height = height ?? phone.Window.Height;
        phone.Shell.TextSize.SystemScale = fontScale;
        phone.Shell.Open(WasserfoerderungModule.HelperId);
        PhoneRender.Settle();
        var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
        if (abfahren)
        {
            page.IsAbfahren = true;
            page.Abfahren.StartenCommand.Execute(null);
            for (var m = 0; m <= 350; m += 10)
            {
                phone.Location.Move(new GeoPoint(Wasserentnahme.Latitude + (m / 111_195.0), Wasserentnahme.Longitude), phone.Time.GetUtcNow(), accuracy: 4);
                phone.Time.Advance(TimeSpan.FromSeconds(1));
            }

            page.Abfahren.BeendenCommand.Execute(null);
            page.Abfahren.ZeigeAbschnitteCommand.Execute(null);
        }
        else
        {
            page.Planen.ZeigeKarteCommand.Execute(null);
            PhoneRender.Settle();
            page.Planen.Karte.TippeCommand.Execute(Wasserentnahme);
            page.Planen.Karte.TippeCommand.Execute(Wasserabgabe);
            PhoneRender.SettleUntil(() => page.Planen.ZeigtStrecke);
            page.Planen.ZeigeAbschnitteCommand.Execute(null);
        }

        PhoneRender.Settle();
        Scroller(Visible(phone, "Loeschen")).ScrollToHome();
        PhoneRender.Settle();
        Visible(phone, "Loeschen").BringIntoView();
        PhoneRender.Settle();
        return phone;
    }

    // PLANEN and ABFAHREN have the same names, and only one of them is on screen.
    private static Control Visible(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name && c.IsEffectivelyVisible);

    private static ScrollViewer Scroller(Control control) =>
        control.FindAncestorOfType<ScrollViewer>() ?? throw new InvalidOperationException($"{control.Name} does not scroll.");

    private static void Tap(PhoneRender phone, string name)
    {
        var control = Visible(phone, name);
        var middle = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), phone.Window)
            ?? throw new InvalidOperationException($"{name} is not in the window.");
        phone.Window.MouseDown(middle, MouseButton.Left);
        phone.Window.MouseUp(middle, MouseButton.Left);
        PhoneRender.Settle();
    }

    private static void AssertInView(PhoneRender phone, string name)
    {
        var control = Visible(phone, name);
        var scroller = Scroller(control);
        var top = control.TranslatePoint(default, scroller)?.Y ?? double.NaN;
        var bottom = top + control.Bounds.Height;
        Assert.True(top >= -0.5 && bottom <= scroller.Viewport.Height + 0.5, $"{name} lies from {top} to {bottom} in a page {scroller.Viewport.Height} high.");
    }
}
