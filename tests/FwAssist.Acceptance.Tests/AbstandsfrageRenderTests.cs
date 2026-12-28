using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using FwAssist.Core.Map;
using FwAssist.Helpers.Wasserfoerderung;

namespace FwAssist.Acceptance.Tests;

// The question before two pumps stand very close together (#315) is seen as a whole, without scrolling.
public class AbstandsfrageRenderTests
{
    private static readonly GeoPoint Wasserentnahme = new(48.1735, 11.2555);
    private static readonly GeoPoint Wasserabgabe = new(48.1815, 11.2495);

    [AvaloniaTheory]
    [InlineData(1, 412, 915)]
    [InlineData(2, 412, 915)]
    [InlineData(1, 915, 412)]
    public void On_abfahren_the_question_takes_the_place_of_the_buttons(double fontScale, double width, double height)
    {
        var phone = Open(fontScale, width, height);
        var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
        page.IsAbfahren = true;
        page.Abfahren.StartenCommand.Execute(null);
        Drive(phone, 0, 350);
        Tap(phone, "PumpeSetzen");
        Drive(phone, 360, 370);
        phone.Capture($"abstandsfrage-abfahren-{fontScale}-{width}-0.png");

        Tap(phone, "PumpeSetzen");
        phone.Capture($"abstandsfrage-abfahren-{fontScale}-{width}-1.png");

        AssertQuestionInView(phone);
        Tap(phone, "TrotzdemSetzen");
        Assert.Equal(3, page.Abfahren.Strecke.Plan?.Pumpen);
        Assert.True(Visible(phone, "PumpeSetzen").IsEffectivelyVisible);
    }

    [AvaloniaTheory]
    [InlineData(1, 412, 915)]
    [InlineData(2, 412, 915)]
    [InlineData(1, 915, 412)]
    public void On_planen_the_question_takes_the_place_of_the_buttons(double fontScale, double width, double height)
    {
        var phone = Open(fontScale, width, height);
        var planen = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current).Planen;
        planen.ZeigeKarteCommand.Execute(null);
        PhoneRender.Settle();
        planen.Karte.TippeCommand.Execute(Wasserentnahme);
        planen.Karte.TippeCommand.Execute(Wasserabgabe);
        PhoneRender.SettleUntil(() => planen.ZeigtStrecke);
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        PhoneRender.Settle();
        while (planen.Strecke.Plan?.Standorte[1] >= SchlauchstreckeViewModel.NaheMeter + SchlauchstreckeViewModel.SchrittMeter)
        {
            planen.Strecke.ZurueckVersetzenCommand.Execute(null);
        }

        PhoneRender.Settle();
        phone.Capture($"abstandsfrage-planen-{fontScale}-{width}-0.png");

        Tap(phone, "Zurueck");
        phone.Capture($"abstandsfrage-planen-{fontScale}-{width}-1.png");

        AssertQuestionInView(phone);
        Tap(phone, "NichtSetzen");
        Assert.True(planen.Strecke.IsVersetzen);
        Assert.True(Visible(phone, "Zurueck").IsEffectivelyVisible);
    }

    private static PhoneRender Open(double fontScale, double width, double height)
    {
        var phone = new PhoneRender();
        (phone.Window.Width, phone.Window.Height) = (width, height);
        phone.Shell.TextSize.SystemScale = fontScale;
        phone.Shell.Open(WasserfoerderungModule.HelperId);
        PhoneRender.Settle();
        return phone;
    }

    private static void Drive(PhoneRender phone, int from, int to)
    {
        for (var m = from; m <= to; m += 10)
        {
            phone.Location.Move(new GeoPoint(Wasserentnahme.Latitude + (m / 111_195.0), Wasserentnahme.Longitude), phone.Time.GetUtcNow(), accuracy: 4);
            phone.Time.Advance(TimeSpan.FromSeconds(1));
        }

        PhoneRender.Settle();
    }

    // PLANEN and ABFAHREN have the same names, and only one of them is on screen.
    private static Control Visible(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name && c.IsEffectivelyVisible);

    private static Rect InWindow(PhoneRender phone, Control control) =>
        new(control.TranslatePoint(default, phone.Window) ?? throw new InvalidOperationException($"{control.Name} is not in the window."), control.Bounds.Size);

    private static void Tap(PhoneRender phone, string name)
    {
        var middle = InWindow(phone, Visible(phone, name)).Center;
        phone.Window.MouseDown(middle, MouseButton.Left);
        phone.Window.MouseUp(middle, MouseButton.Left);
        PhoneRender.Settle();
    }

    private static void AssertQuestionInView(PhoneRender phone)
    {
        var page = InWindow(phone, Visible(phone, "Kartenseite")).Inflate(0.5);
        foreach (var name in new[] { "Abstandsfrage", "Frage", "NichtSetzen", "TrotzdemSetzen" })
        {
            var control = Visible(phone, name);
            Assert.Null(control.FindAncestorOfType<ScrollViewer>());
            Assert.True(page.Contains(InWindow(phone, control)), $"{name} at {InWindow(phone, control)} is not within {page}.");
        }

        // The button that asked is gone: without a focus of its own TalkBack starts again at the title bar (#328).
        Assert.True(Visible(phone, "NichtSetzen").IsFocused);
    }
}
