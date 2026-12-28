using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using FwAssist.AppLogic.Services;
using FwAssist.Core.Map;
using FwAssist.Helpers.Wasserfoerderung;

namespace FwAssist.Acceptance.Tests;

// GPX SPEICHERN on the page behind PUMPEN, GPX UND EINSTELLUNGEN, in both tabs (#314).
public class GpxRenderTests
{
    private static readonly GeoPoint Wasserentnahme = new(48.1735, 11.2555);
    private static readonly GeoPoint Wasserabgabe = new(48.1815, 11.2495);

    [AvaloniaTheory]
    [InlineData(true, 1)]
    [InlineData(false, 1)]
    [InlineData(false, 2)]
    public void A_tap_saves_the_route_and_the_page_says_so_beside_the_button(bool abfahren, double fontScale)
    {
        var phone = OpenAbschnitte(abfahren, fontScale);
        ScrollTo(phone, "GpxSpeichern");
        phone.Capture($"gpx-{(abfahren ? "abfahren" : "planen")}-{fontScale}-0.png");
        Assert.Equal(GpxAusgabe.ErklaerungText, Assert.IsType<TextBlock>(Visible(phone, "GpxErklaerung")).Text);
        Assert.True(Visible(phone, "GpxSpeichern").Bounds.Height >= 47.5);

        Tap(phone, "GpxSpeichern");
        ScrollTo(phone, "GpxSpeichern");
        phone.Capture($"gpx-{(abfahren ? "abfahren" : "planen")}-{fontScale}-1.png");

        Assert.Single(phone.FileSaver.Saved);
        Assert.Equal(GpxAusgabe.GespeichertText, Assert.IsType<TextBlock>(Visible(phone, "GpxMeldung")).Text);
    }

    // The calculation grows with the route, so nothing to tap stands below it (#325).
    [AvaloniaTheory]
    [InlineData(true, 1)]
    [InlineData(true, 2)]
    [InlineData(false, 1)]
    [InlineData(false, 2)]
    public void The_buttons_follow_the_list_and_the_calculation_is_the_last_thing_on_the_page(bool abfahren, double fontScale)
    {
        var phone = OpenAbschnitte(abfahren, fontScale);
        var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
        page.Einstellungen.Leitungszahlen[1].IsSelected = !abfahren;
        PhoneRender.Settle();
        ScrollTo(phone, "Abgabe");
        phone.Capture($"wasserabgabe-{(abfahren ? "abfahren" : "planen")}-{fontScale}.png");

        string[] order = ["Liste", "Abgabe", "GpxErklaerung", "GpxSpeichern", "Einstellungen", .. abfahren ? new[] { "Fortsetzen" } : [], "Loeschen", "Rechenweg"];
        var tops = order.Select(name => Visible(phone, name).TranslatePoint(default, phone.Window)?.Y ?? double.NaN).ToList();
        Assert.Equal(tops.Order(), tops);

        var scroller = Assert.IsType<ScrollViewer>(Visible(phone, "Rechenweg").FindAncestorOfType<ScrollViewer>());
        foreach (var text in Visible(phone, "Abgabe").GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible))
        {
            Assert.True(text.TextLayout.WidthIncludingTrailingWhitespace <= text.Bounds.Width + 0.5, $"\"{text.Text}\" is cut off.");
        }

        // "29 B-Schläuche" stays on one line, whatever the text size.
        Assert.All(
            Visible(phone, "Liste").GetVisualDescendants().OfType<TextBlock>().Where(t => t.Classes.Contains("schlauch")),
            t => Assert.Single(t.TextLayout.TextLines));

        scroller.ScrollToEnd();
        PhoneRender.Settle();
        phone.Capture($"rechenweg-{(abfahren ? "abfahren" : "planen")}-{fontScale}.png");
    }

    [AvaloniaFact]
    public void A_failure_is_shown_beside_the_button()
    {
        var phone = OpenAbschnitte(abfahren: false, fontScale: 1);
        phone.FileSaver.Failure = new FileSaveException("Datei nicht gespeichert. Anderen Ordner wählen und noch einmal speichern.");
        ScrollTo(phone, "GpxSpeichern");

        Tap(phone, "GpxSpeichern");
        ScrollTo(phone, "GpxSpeichern");
        phone.Capture("gpx-fehler.png");

        Assert.Equal(phone.FileSaver.Failure.Message, Assert.IsType<TextBlock>(Visible(phone, "GpxFehler")).Text);
    }

    private static PhoneRender OpenAbschnitte(bool abfahren, double fontScale)
    {
        var phone = new PhoneRender();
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
        return phone;
    }

    // PLANEN and ABFAHREN have the same names, and only one of them is on screen.
    private static Control Visible(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name && c.IsEffectivelyVisible);

    private static void ScrollTo(PhoneRender phone, string name)
    {
        Visible(phone, name).BringIntoView();
        PhoneRender.Settle();
    }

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
