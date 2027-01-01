using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.Helpers.Hydranten;
using FwAssist.Helpers.Hydranten.Ui;
using FwAssist.Helpers.Wasserfoerderung;

namespace FwAssist.Acceptance.Tests;

// Sideways, as in a holder in the vehicle, both helpers with a map put what belongs to it on the
// right. The list and the buttons of the Hydrantenkarte left the map 290 of 800 dp (#337).
public class KartenteilungTests
{
    private const double PanelWidth = 420;

    private static (PhoneRender Phone, HydrantenkarteViewModel Page) OpenHydrantenkarte(int width, int height, double fontScale = 1)
    {
        var phone = new PhoneRender();
        phone.Window.Width = width;
        phone.Window.Height = height;
        phone.Shell.TextSize.SystemScale = fontScale;
        phone.Shell.Open(HydrantenModule.HelperId);
        var page = Assert.IsType<HydrantenkarteViewModel>(phone.Shell.Current);
        PhoneRender.SettleUntil(() => page.Hydranten.Count > 0);
        return (phone, page);
    }

    private static void Show(HydrantenkarteViewModel page, string state)
    {
        if (state != "setzen")
        {
            page.TapCommand.Execute(FictionalRegionPack.Musterstrasse1);
        }

        switch (state)
        {
            case "liste":
                page.NaechsteHydrantenCommand.Execute(null);
                break;
            case "karte":
                page.NaechsteHydrantenCommand.Execute(null);
                page.WaehleCommand.Execute(page.Nearest[1]);
                break;
            case "loeschen":
                page.FahrzeugLoeschenCommand.Execute(null);
                break;
            default:
                break;
        }

        PhoneRender.Settle();
    }

    private static Control Named(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<Control>().First(c => c.Name == name && c.IsEffectivelyVisible);

    private static bool IsShown(PhoneRender phone, string name) =>
        phone.Window.GetVisualDescendants().OfType<Control>().Any(c => c.Name == name && c.IsEffectivelyVisible);

    private static Rect InWindow(PhoneRender phone, Control control)
    {
        var at = control.TranslatePoint(default, phone.Window) ?? throw new InvalidOperationException($"{control.Name} is not in the window.");
        return new Rect(at, control.Bounds.Size);
    }

    private static Rect Page(PhoneRender phone) =>
        InWindow(phone, Named(phone, "MapArea").FindAncestorOfType<UserControl>() ?? throw new InvalidOperationException("The map is on no page."));

    [AvaloniaTheory]
    [InlineData("setzen")]
    [InlineData("fahrzeug")]
    [InlineData("karte")]
    [InlineData("loeschen")]
    public void On_a_wide_screen_the_map_keeps_its_height(string state)
    {
        var (phone, page) = OpenHydrantenkarte(1280, 800);

        Show(page, state);

        var whole = Page(phone);
        var map = InWindow(phone, Named(phone, "MapArea"));
        Assert.Equal(whole.Height, map.Height, precision: 0);
        Assert.Equal(whole.Width - PanelWidth, map.Width, precision: 0);
        phone.Capture($"hydrantenkarte-quer-{state}.png");
    }

    [AvaloniaTheory]
    [InlineData(1280, 800)]
    [InlineData(915, 412)]
    public void On_a_wide_screen_the_list_stands_beside_the_map(int width, int height)
    {
        var (phone, page) = OpenHydrantenkarte(width, height);

        Show(page, "liste");

        var whole = Page(phone);
        var map = InWindow(phone, Named(phone, "MapArea"));
        var list = InWindow(phone, Named(phone, "PanelScroll"));
        var actions = InWindow(phone, Named(phone, "Actions"));
        Assert.Equal(whole.Height, map.Height, precision: 0);
        Assert.True(list.Left >= map.Right, "The list stands beside the map.");
        Assert.Equal(whole.Top + 12, list.Top, precision: 0);
        Assert.Equal(whole.Bottom - 12, actions.Bottom, precision: 0);
        phone.Capture($"hydrantenkarte-quer-liste-{width}.png");
    }

    // The space over the buttons stood empty until a list or a card was open.
    [AvaloniaTheory]
    [InlineData("setzen", true)]
    [InlineData("fahrzeug", true)]
    [InlineData("loeschen", true)]
    [InlineData("liste", false)]
    [InlineData("karte", false)]
    public void On_a_wide_screen_the_free_space_over_the_buttons_explains_the_map(string state, bool explains)
    {
        var (phone, page) = OpenHydrantenkarte(1280, 800);

        Show(page, state);

        Assert.Equal(explains, IsShown(phone, "Anleitung"));
        phone.Capture($"hydrantenkarte-anleitung-{state}.png");
    }

    [AvaloniaTheory]
    [InlineData(412, 915)]
    [InlineData(800, 1280)]
    public void Upright_the_room_belongs_to_the_map_and_not_to_an_explanation(int width, int height)
    {
        var (phone, page) = OpenHydrantenkarte(width, height);

        Show(page, "fahrzeug");

        Assert.False(IsShown(phone, "Anleitung"));
    }

    [AvaloniaTheory]
    [InlineData(1280, 800)]
    [InlineData(915, 412)]
    public void The_explanation_scrolls_at_a_large_font_and_the_buttons_stay(int width, int height)
    {
        var (phone, page) = OpenHydrantenkarte(width, height, fontScale: 2);

        Show(page, "fahrzeug");

        var scroll = InWindow(phone, Named(phone, "PanelScroll"));
        var actions = InWindow(phone, Named(phone, "Actions"));
        Assert.True(IsShown(phone, "Anleitung"));
        Assert.True(scroll.Bottom <= actions.Top, "The explanation ends above the buttons.");
        Assert.Equal(Page(phone).Bottom - 12, actions.Bottom, precision: 0);
        phone.Capture($"hydrantenkarte-anleitung-gross-{width}.png");
    }

    // A new tablet has no Kartenpaket and no vehicle: no button applies, and the column stood empty.
    [AvaloniaTheory]
    [InlineData(1280, 800)]
    [InlineData(412, 915)]
    public void Without_anything_in_the_panel_the_map_takes_the_whole_page(int width, int height)
    {
        var phone = new PhoneRender(mapPack: false);
        phone.Window.Width = width;
        phone.Window.Height = height;
        phone.Shell.Open(HydrantenModule.HelperId);
        PhoneRender.Settle();
        phone.Capture($"hydrantenkarte-ohne-paket-{width}.png");

        Assert.Equal(Page(phone), InWindow(phone, Named(phone, "MapArea")));
    }

    [AvaloniaFact]
    public void On_a_wide_screen_at_a_large_font_the_list_scrolls_and_the_buttons_stay()
    {
        var (phone, page) = OpenHydrantenkarte(1280, 800, fontScale: 2);

        Show(page, "liste");

        var scroll = (ScrollViewer)Named(phone, "PanelScroll");
        var actions = InWindow(phone, Named(phone, "Actions"));
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height, $"The list is {scroll.Extent.Height} high in a panel of {scroll.Viewport.Height} and scrolls.");
        Assert.True(InWindow(phone, scroll).Bottom <= actions.Top, "The list ends above the buttons.");
        Assert.Equal(Page(phone).Bottom - 12, actions.Bottom, precision: 0);
        phone.Capture("hydrantenkarte-quer-liste-gross.png");
    }

    // Upright the card takes what the map's share leaves, which is more than two thirds of a tall phone.
    [AvaloniaTheory]
    [InlineData(412, 915)]
    [InlineData(800, 1280)]
    public void Upright_the_map_lies_above_the_panel_and_keeps_its_share(int width, int height)
    {
        var (phone, page) = OpenHydrantenkarte(width, height, fontScale: 2);
        Show(page, "karte");
        ((ScrollViewer)Named(phone, "PanelScroll")).Content = new Border { Height = 3000 };
        PhoneRender.Settle();

        var whole = Page(phone);
        var map = InWindow(phone, Named(phone, "MapArea"));

        Assert.Equal(whole.Width, map.Width, precision: 0);
        Assert.Equal(HydrantenkarteView.MapShare, map.Height, precision: 0);
    }

    [AvaloniaFact]
    public async Task The_richtungspfeil_covers_the_whole_page_on_a_wide_screen()
    {
        var (phone, page) = OpenHydrantenkarte(1280, 800);
        Show(page, "karte");

        await page.PfeilStartenCommand.ExecuteAsync(null);
        PhoneRender.Settle();

        var cover = Named(phone, "Richtungspfeil").GetVisualParent<Panel>();
        Assert.NotNull(cover);
        Assert.Equal(Page(phone), InWindow(phone, cover));
        phone.Capture("hydrantenkarte-quer-pfeil.png");
    }

    [AvaloniaFact]
    public void The_vehicle_stays_in_the_middle_of_the_map_when_the_tablet_turns()
    {
        var (phone, page) = OpenHydrantenkarte(800, 1280);
        Show(page, "fahrzeug");
        page.Map.Center = FictionalRegionPack.Musterstrasse1;
        PhoneRender.Settle();

        phone.Window.Width = 1280;
        phone.Window.Height = 800;
        PhoneRender.Settle();

        Assert.Equal(FictionalRegionPack.Musterstrasse1, page.Map.Center);
    }

    [AvaloniaTheory]
    [InlineData(1280, 800, PanelWidth)]
    [InlineData(700, 412, 350)]
    public void The_panel_of_the_wasserfoerderung_is_half_as_wide_as_the_page_and_no_wider_than_it_needs(int width, int height, double expected)
    {
        var phone = new PhoneRender();
        phone.Window.Width = width;
        phone.Window.Height = height;
        phone.Shell.Open(WasserfoerderungModule.HelperId);
        var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
        page.Planen.ZeigeKarteCommand.Execute(null);
        PhoneRender.Settle();

        var map = Named(phone, "Karte");

        Assert.Equal(width - expected, map.Bounds.Width, precision: 0);
        phone.Capture($"wasserfoerderung-quer-{width}.png");
    }
}
