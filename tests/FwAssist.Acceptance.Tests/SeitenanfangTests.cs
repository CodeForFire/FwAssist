using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using FwAssist.Core.Map;
using FwAssist.Helpers.Wasserfoerderung;

namespace FwAssist.Acceptance.Tests;

// The button that opens the list of pumps goes away with the map, and so does each other button that
// changes the page. Without a focus on the new page TalkBack starts again at the title bar (#328).
public class SeitenanfangTests
{
    private static readonly GeoPoint Wasserentnahme = new(48.1735, 11.2555);
    private static readonly GeoPoint Wasserabgabe = new(48.1815, 11.2495);

    [AvaloniaTheory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void The_list_of_pumps_opens_with_the_focus_on_its_first_heading(bool abfahren, bool behaelter)
    {
        var (phone, page) = OpenKarte(abfahren, behaelter);

        Tap(phone, "ZuAbschnitten");
        phone.Capture($"seitenanfang-{abfahren}-{behaelter}.png");

        var strecke = abfahren ? page.Abfahren.Strecke : page.Planen.Strecke;
        Assert.Equal(strecke.HasHinweise ? "ACHTUNG" : "PUMPEN UND ABSCHNITTE", Focused(phone));

        // Opened again it starts at the top again, wherever it was left.
        Scroller(phone).ScrollToEnd();
        PhoneRender.Settle();
        Tap(phone, "ZurKarte");
        Tap(phone, "ZuAbschnitten");
        Assert.Equal(strecke.HasHinweise ? "ACHTUNG" : "PUMPEN UND ABSCHNITTE", Focused(phone));
        Assert.Equal(0, Scroller(phone).Offset.Y, tolerance: 0.5);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_map_and_the_settings_open_with_the_focus_on_them(bool abfahren)
    {
        var (phone, _) = OpenKarte(abfahren, behaelter: true);
        Tap(phone, "ZuAbschnitten");

        Tap(phone, "ZurKarte");
        Assert.Equal("SCHLAUCHSTRECKE", Focused(phone));

        Tap(phone, "ZuAbschnitten");
        Visible(phone, "Einstellungen").BringIntoView();
        PhoneRender.Settle();
        Tap(phone, "Einstellungen");
        var focused = Assert.IsAssignableFrom<Control>(phone.Window.FocusManager?.GetFocusedElement());
        Assert.True(Visible(phone, "Einstellungsseite").IsVisualAncestorOf(focused));
        Assert.Equal(abfahren, Focused(phone) == "SO GEHT ES");
    }

    // On a tablet the settings are two panes side by side, and each scrolls on its own.
    [AvaloniaFact]
    public void Both_panes_of_the_settings_open_at_their_top()
    {
        var phone = new PhoneRender();
        (phone.Window.Width, phone.Window.Height) = (1200, 420);
        phone.Shell.Open(WasserfoerderungModule.HelperId);
        PhoneRender.Settle();
        var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
        page.IsAbfahren = true;
        PhoneRender.Settle();
        string[] panes = ["Eingaben", "Ergebnisse"];
        foreach (var name in panes)
        {
            var pane = Assert.IsType<ScrollViewer>(Visible(phone, name));
            pane.ScrollToEnd();
            PhoneRender.Settle();
            Assert.True(pane.Offset.Y > 1, $"{name} must scroll for this test to mean anything.");
        }

        page.Abfahren.ZeigeKarteCommand.Execute(null);
        PhoneRender.Settle();
        page.Abfahren.ZeigeEinstellungenCommand.Execute(null);
        PhoneRender.Settle();

        Assert.All(panes, name => Assert.Equal(0, Assert.IsType<ScrollViewer>(Visible(phone, name)).Offset.Y, tolerance: 0.5));
    }

    // The title above it names the GPS accuracy, and TalkBack reads a text that has its focus out at each change.
    [AvaloniaFact]
    public void A_drive_that_goes_on_starts_with_a_text_that_does_not_change()
    {
        var (phone, _) = OpenKarte(abfahren: true, behaelter: false);
        Tap(phone, "ZuAbschnitten");

        Visible(phone, "Fortsetzen").BringIntoView();
        PhoneRender.Settle();
        Tap(phone, "Fortsetzen");

        Assert.Equal("Noch verfügbarer Druck", Focused(phone));
    }

    [AvaloniaFact]
    public void The_map_leaves_the_focus_alone_while_an_alarm_is_read_out()
    {
        var phone = new PhoneRender();
        phone.Shell.Open(WasserfoerderungModule.HelperId);
        PhoneRender.Settle();
        var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
        page.IsAbfahren = true;
        page.Abfahren.StartenCommand.Execute(null);
        for (var m = 0; m <= 1400 && !page.Abfahren.IsAlarm; m += 10)
        {
            phone.Location.Move(new GeoPoint(Wasserentnahme.Latitude + (m / 111_195.0), Wasserentnahme.Longitude), phone.Time.GetUtcNow(), accuracy: 4);
            phone.Time.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.True(page.Abfahren.IsAlarm);
        page.Abfahren.ZeigeEinstellungenCommand.Execute(null);
        PhoneRender.Settle();
        page.Abfahren.ZeigeKarteCommand.Execute(null);
        PhoneRender.Settle();

        Assert.True(Visible(phone, "Verstanden").IsEffectivelyVisible);
        Assert.False(Visible(phone, "Kartenseite").IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void Coming_back_to_the_list_over_the_tabs_leaves_the_focus_on_the_tab()
    {
        var (phone, _) = OpenKarte(abfahren: false, behaelter: true);
        Tap(phone, "ZuAbschnitten");

        Tap(phone, "AbfahrenTab");
        Tap(phone, "PlanenTab");

        Assert.True(Visible(phone, "Abschnittsseite").IsEffectivelyVisible);
        Assert.True(Visible(phone, "PlanenTab").IsFocused);
    }

    private static (PhoneRender Phone, WasserfoerderungViewModel Page) OpenKarte(bool abfahren, bool behaelter)
    {
        var phone = new PhoneRender();
        phone.Shell.Open(WasserfoerderungModule.HelperId);
        PhoneRender.Settle();
        var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
        page.Einstellungen.Abgaben[behaelter ? 1 : 0].IsSelected = true;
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
        }
        else
        {
            page.Planen.ZeigeKarteCommand.Execute(null);
            PhoneRender.Settle();
            page.Planen.Karte.TippeCommand.Execute(Wasserentnahme);
            page.Planen.Karte.TippeCommand.Execute(Wasserabgabe);
            PhoneRender.SettleUntil(() => page.Planen.ZeigtStrecke);
        }

        PhoneRender.Settle();
        return (phone, page);
    }

    private static string? Focused(PhoneRender phone) => (phone.Window.FocusManager?.GetFocusedElement() as TextBlock)?.Text;

    // PLANEN and ABFAHREN have the same names, and only one of them is on screen.
    private static Control Visible(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name && c.IsEffectivelyVisible);

    private static ScrollViewer Scroller(PhoneRender phone) =>
        Visible(phone, "Abschnittsseite").GetVisualDescendants().OfType<ScrollViewer>().First();

    private static void Tap(PhoneRender phone, string name)
    {
        var control = Visible(phone, name);
        var middle = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), phone.Window)
            ?? throw new InvalidOperationException($"{name} is not in the window.");
        phone.Window.MouseDown(middle, MouseButton.Left);
        phone.Window.MouseUp(middle, MouseButton.Left);
        PhoneRender.Settle();
    }
}
