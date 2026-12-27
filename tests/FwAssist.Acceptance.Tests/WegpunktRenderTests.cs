using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using FwAssist.Core.Map;
using FwAssist.Helpers.Wasserfoerderung;

namespace FwAssist.Acceptance.Tests;

// The buttons that move and delete a single Wegpunkt (#317) are all in view and large enough for gloves.
public class WegpunktRenderTests
{
    private static readonly GeoPoint Wasserentnahme = new(48.1735, 11.2555);
    private static readonly GeoPoint Wasserabgabe = new(48.1815, 11.2495);

    [AvaloniaTheory]
    [InlineData(1, 412, 915)]
    [InlineData(2, 412, 915)]
    [InlineData(1, 915, 412)]
    public void A_wegpunkt_is_chosen_and_deleted_with_buttons_in_view(double fontScale, double width, double height)
    {
        var phone = new PhoneRender();
        (phone.Window.Width, phone.Window.Height) = (width, height);
        phone.Shell.TextSize.SystemScale = fontScale;
        phone.Shell.Open(WasserfoerderungModule.HelperId);
        PhoneRender.Settle();
        var planen = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current).Planen;
        planen.ZeigeKarteCommand.Execute(null);
        PhoneRender.Settle();
        planen.Karte.TippeCommand.Execute(Wasserentnahme);
        planen.Karte.TippeCommand.Execute(Wasserabgabe);
        PhoneRender.SettleUntil(() => planen.ZeigtStrecke);
        foreach (var wegpunkt in new[] { new GeoPoint(48.1765, 11.2555), new GeoPoint(48.1815, 11.2525) })
        {
            planen.WegpunktSetzenCommand.Execute(null);
            planen.Karte.TippeCommand.Execute(wegpunkt);
            PhoneRender.SettleUntil(() => !planen.IsRechnet);
        }

        PhoneRender.Settle();
        phone.Capture($"wegpunkt-{fontScale}-{width}-0.png");
        AssertInView(phone, "WegpunktAendern");

        Tap(phone, "WegpunktAendern");
        phone.Capture($"wegpunkt-{fontScale}-{width}-1.png");

        Assert.True(planen.IsWegpunktGewaehlt);
        foreach (var name in new[] { "WegpunktLoeschen", "NaechsterWegpunkt", "WegpunktFertig" })
        {
            AssertInView(phone, name);
        }

        Tap(phone, "NaechsterWegpunkt");
        Assert.Equal(1, planen.GewaehlterWegpunkt);
        Tap(phone, "WegpunktLoeschen");
        PhoneRender.SettleUntil(() => !planen.IsRechnet);
        Assert.Single(planen.Karte.Marken, m => m.IsWegpunkt);
    }

    private static Control Visible(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name && c.IsEffectivelyVisible);

    private static Rect Place(PhoneRender phone, Control control) =>
        new(control.TranslatePoint(default, phone.Window) ?? throw new InvalidOperationException($"{control.Name} is not in the window."), control.Bounds.Size);

    private static void AssertInView(PhoneRender phone, string name)
    {
        var place = Place(phone, Visible(phone, name));
        Assert.True(place.Height >= 47.5, $"{name} is {place.Height} high.");
        Assert.True(place.Top >= 0 && place.Bottom <= phone.Window.Height + 0.5, $"{name} lies from {place.Top} to {place.Bottom}.");
    }

    private static void Tap(PhoneRender phone, string name)
    {
        var middle = Place(phone, Visible(phone, name)).Center;
        phone.Window.MouseDown(middle, MouseButton.Left);
        phone.Window.MouseUp(middle, MouseButton.Left);
        PhoneRender.Settle();
    }
}
