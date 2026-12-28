using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using FwAssist.Core.Map;
using FwAssist.Helpers.Wasserfoerderung;

namespace FwAssist.Acceptance.Tests;

// The Wasserabgabe into an open Behälter (#304): its settings, its mark, and the question at the end of a drive.
public class BehaelterRenderTests
{
    private static readonly GeoPoint Wasserentnahme = new(48.1735, 11.2555);
    private static readonly GeoPoint Wasserabgabe = new(48.1815, 11.2495);

    private static (PhoneRender Phone, WasserfoerderungViewModel Page) Open(double fontScale, double width, double height, bool behaelter = true)
    {
        var phone = new PhoneRender();
        (phone.Window.Width, phone.Window.Height) = (width, height);
        phone.Shell.TextSize.SystemScale = fontScale;
        phone.Shell.Open(WasserfoerderungModule.HelperId);
        PhoneRender.Settle();
        var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
        page.Einstellungen.Abgaben[behaelter ? 1 : 0].IsSelected = true;
        PhoneRender.Settle();
        return (phone, page);
    }

    [AvaloniaTheory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(1, false)]
    public void The_restdruck_is_asked_for_only_with_a_behaelter(double fontScale, bool behaelter)
    {
        var (phone, _) = Open(fontScale, 412, 915, behaelter);
        var form = Visible(phone, "Form");

        Assert.IsType<ScrollViewer>(form).ScrollToEnd();
        Visible(phone, "Abgaben").BringIntoView();
        PhoneRender.Settle();
        phone.Capture($"behaelter-einstellungen-{fontScale}-{behaelter}.png");

        Assert.Equal(behaelter, All(phone, "Restdruck").Single(c => c.FindAncestorOfType<UserControl>()?.IsEffectivelyVisible == true).IsEffectivelyVisible);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_map_and_the_list_show_what_stands_at_the_wasserabgabe(bool behaelter)
    {
        var (phone, page) = Open(1, 412, 915, behaelter);
        page.Planen.ZeigeKarteCommand.Execute(null);
        PhoneRender.Settle();
        page.Planen.Karte.TippeCommand.Execute(Wasserentnahme);
        page.Planen.Karte.TippeCommand.Execute(Wasserabgabe);
        PhoneRender.SettleUntil(() => page.Planen.ZeigtStrecke);
        PhoneRender.Settle();
        phone.Capture($"behaelter-karte-{behaelter}.png");
        Assert.Single(page.Planen.Karte.Marken, m => behaelter ? m.IsBehaelter : m.IsAbgabe);

        page.Planen.ZeigeAbschnitteCommand.Execute(null);
        PhoneRender.Settle();
        phone.Capture($"behaelter-abschnitte-{behaelter}.png");
        var liste = Visible(phone, "Liste").GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
        Assert.All(page.Planen.Strecke.Abschnitte, z =>
        {
            Assert.Contains(z.Schlauchweg, liste);
            Assert.Contains(z.Schlaeuche, liste);
        });
        var abgabe = Visible(phone, "Abgabe").GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
        Assert.Equal(2, abgabe.Count);
        Assert.StartsWith("Wasserabgabe bei ", abgabe[0], StringComparison.Ordinal);
        Assert.Equal(behaelter ? "In offenen Behälter · offene Schaltreihe" : "An Pumpe · geschlossene Schaltreihe", abgabe[1]);
    }

    [AvaloniaTheory]
    [InlineData(1, 412, 915)]
    [InlineData(2, 412, 915)]
    [InlineData(1, 915, 412)]
    public void A_second_tap_on_wasserabgabe_setzen_keeps_the_pump(double fontScale, double width, double height)
    {
        var (phone, page) = Open(fontScale, width, height);
        page.IsAbfahren = true;
        page.Abfahren.StartenCommand.Execute(null);
        for (var m = 0; m <= 1400 && !page.Abfahren.IsAlarm; m += 10)
        {
            phone.Location.Move(new GeoPoint(Wasserentnahme.Latitude + (m / 111_195.0), Wasserentnahme.Longitude), phone.Time.GetUtcNow(), accuracy: 4);
            phone.Time.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.True(page.Abfahren.IsAlarm);
        page.Abfahren.VerstandenCommand.Execute(null);
        PhoneRender.Settle();
        var beenden = Place(phone, Visible(phone, "Beenden")).Center;
        Tap(phone, beenden);
        phone.Capture($"behaelter-frage-{fontScale}-{width}.png");

        Assert.True(page.Abfahren.HasWeglassfrage);
        AssertInView(phone, "PumpeWeglassen");
        AssertInView(phone, "PumpeBehalten");

        // The answer that changes nothing, although it is the second one (#328).
        Assert.True(Visible(phone, "PumpeBehalten").IsFocused);
        var pumpen = page.Abfahren.Strecke.Plan?.Pumpen;
        Tap(phone, beenden);
        Assert.False(page.Abfahren.HasWeglassfrage);
        Assert.Equal(pumpen, page.Abfahren.Strecke.Plan?.Pumpen);
    }

    private static IEnumerable<Control> All(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<Control>().Where(c => c.Name == name);

    private static Control Visible(PhoneRender phone, string name) => All(phone, name).Single(c => c.IsEffectivelyVisible);

    private static Rect Place(PhoneRender phone, Control control) =>
        new(control.TranslatePoint(default, phone.Window) ?? throw new InvalidOperationException($"{control.Name} is not in the window."), control.Bounds.Size);

    private static void AssertInView(PhoneRender phone, string name)
    {
        var place = Place(phone, Visible(phone, name));
        Assert.True(place.Height >= 47.5, $"{name} is {place.Height} high.");
        Assert.True(place.Top >= 0 && place.Bottom <= phone.Window.Height + 0.5, $"{name} lies from {place.Top} to {place.Bottom}.");
    }

    private static void Tap(PhoneRender phone, Point at)
    {
        phone.Window.MouseDown(at, MouseButton.Left);
        phone.Window.MouseUp(at, MouseButton.Left);
        PhoneRender.Settle();
    }
}
