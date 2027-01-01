using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.Composition;
using FwAssist.Helpers.Funkalphabet;
using FwAssist.Helpers.Hydranten;
using FwAssist.Helpers.Sandsack;
using FwAssist.Helpers.Schaummittel;
using FwAssist.Helpers.Wasserfoerderung;
using FwAssist.Ui.Views;

namespace FwAssist.Acceptance.Tests;

// On a tablet or a phone held sideways a page keeps to one column in the middle instead of
// stretching a tile or a button across the whole screen. The Hydrantenkarte is the page that
// needs the screen (#129).
public class ContentColumnTests
{
    private const double Column = 640;
    private const int Tablet = 800;

    public static TheoryData<string> Pages
    {
        get
        {
            var pages = new TheoryData<string> { "Übersicht", "Einstellungen", "Info" };
            foreach (var module in CompositionRoot.Modules.Where(m => m.Id is not (HydrantenModule.HelperId or WasserfoerderungModule.HelperId)))
            {
                pages.Add(module.Id);
            }

            return pages;
        }
    }

    private static PhoneRender Open(string page, int width)
    {
        var phone = new PhoneRender();
        phone.Window.Width = width;
        switch (page)
        {
            case "Übersicht":
                break;
            case "Einstellungen":
                phone.Shell.Home.OpenSettingsCommand.Execute(null);
                break;
            case "Info":
                phone.Shell.Home.OpenAboutCommand.Execute(null);
                break;
            default:
                phone.Shell.Open(page);
                break;
        }

        PhoneRender.Settle();
        return phone;
    }

    // The view the shell shows for the current page.
    private static UserControl PageView(PhoneRender phone)
    {
        var page = phone.Window.GetVisualDescendants().OfType<ContentControl>().Single(c => c.Name == "Page");
        return page.GetVisualDescendants().OfType<UserControl>().First();
    }

    // Where that view lies in the window.
    private static Rect PageBounds(PhoneRender phone)
    {
        var view = PageView(phone);
        var at = view.TranslatePoint(default, phone.Window) ?? throw new InvalidOperationException("The page is not in the window.");
        return new Rect(at, view.Bounds.Size);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Pages))]
    public void On_a_tablet_a_page_keeps_to_a_column_in_the_middle(string page)
    {
        var phone = Open(page, Tablet);

        var bounds = PageBounds(phone);

        Assert.Equal(Column, bounds.Width, precision: 0);
        Assert.Equal((Tablet - Column) / 2, bounds.X, precision: 0);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Pages))]
    public void On_a_phone_a_page_is_as_wide_as_the_screen(string page)
    {
        var phone = Open(page, 412);

        var bounds = PageBounds(phone);

        Assert.Equal(412, bounds.Width, precision: 0);
        Assert.Equal(0, bounds.X, precision: 0);
    }

    // A page with the class "flaeche" lays itself out on a tablet, up to 1280 dp (#335). No page has
    // it yet, so the test gives it to one that is otherwise a column.
    [AvaloniaTheory]
    [InlineData(412, 412)]
    [InlineData(Tablet, Tablet)]
    [InlineData(1280, 1280)]
    [InlineData(1600, 1280)]
    public void On_a_tablet_a_page_with_its_own_layout_uses_the_width(int window, int expected)
    {
        var phone = Open(FunkalphabetModule.HelperId, window);
        PageView(phone).Classes.Add("flaeche");
        PhoneRender.Settle();

        var bounds = PageBounds(phone);

        Assert.Equal(expected, bounds.Width, precision: 0);
        Assert.Equal((window - expected) / 2.0, bounds.X, precision: 0);
    }

    [AvaloniaTheory]
    [InlineData(HydrantenModule.HelperId)]
    [InlineData(WasserfoerderungModule.HelperId)]
    public void A_helper_with_a_map_keeps_the_whole_screen(string helperId)
    {
        var phone = Open(helperId, Tablet);

        var bounds = PageBounds(phone);

        Assert.Equal(Tablet, bounds.Width, precision: 0);
        Assert.Equal(0, bounds.X, precision: 0);
    }

    [AvaloniaFact]
    public void The_settings_of_the_wasserfoerderung_keep_to_the_column_although_its_map_does_not()
    {
        var phone = Open(WasserfoerderungModule.HelperId, Tablet);

        var form = phone.Window.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "Einstellungsseite" && g.IsEffectivelyVisible);
        var at = form.TranslatePoint(default, phone.Window) ?? throw new InvalidOperationException("The settings are not in the window.");

        Assert.Equal(Column, form.Bounds.Width, precision: 0);
        Assert.Equal((Tablet - Column) / 2, at.X, precision: 0);
    }

    [AvaloniaFact]
    public void The_map_of_the_wasserfoerderung_keeps_its_height_on_a_phone_held_sideways()
    {
        var phone = new PhoneRender();
        phone.Window.Width = 915;
        phone.Window.Height = 412;
        phone.Shell.Open(WasserfoerderungModule.HelperId);
        var page = Assert.IsType<WasserfoerderungViewModel>(phone.Shell.Current);
        page.Planen.ZeigeKarteCommand.Execute(null);
        PhoneRender.Settle();

        var seite = phone.Window.GetVisualDescendants().OfType<Control>().First(c => c.Name == "Kartenseite" && c.IsEffectivelyVisible);
        var karte = phone.Window.GetVisualDescendants().OfType<Control>().First(c => c.Name == "Karte" && c.IsEffectivelyVisible);

        Assert.Equal(seite.Bounds.Height, karte.Bounds.Height, precision: 0);
    }

    [AvaloniaFact]
    public void The_tabs_of_a_helper_lie_in_the_column_above_what_they_switch()
    {
        var phone = Open(SchaummittelModule.HelperId, Tablet);

        var tabs = phone.Window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "Tabs");
        var at = tabs.TranslatePoint(default, phone.Window) ?? throw new InvalidOperationException("The tabs are not in the window.");

        Assert.Equal((Tablet - Column) / 2, at.X, precision: 0);
        Assert.Equal(Column, tabs.Bounds.Width, precision: 0);
    }

    // A field is a UserControl too, shown through a ContentControl of its own. Only the page the
    // shell shows is limited.
    [AvaloniaFact]
    public void A_field_inside_a_page_is_not_limited_itself()
    {
        var phone = Open(SandsackModule.HelperId, Tablet);

        var fields = phone.Window.GetVisualDescendants().OfType<NumberFieldView>().ToList();

        Assert.NotEmpty(fields);
        Assert.All(fields, f => Assert.True(double.IsPositiveInfinity(f.MaxWidth), $"a field is limited to {f.MaxWidth}"));
    }
}
