using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.Helpers.DekonPlatz;
using FwAssist.Helpers.Dokumente;
using FwAssist.Helpers.Funkalphabet;
using FwAssist.Helpers.Kennzeichnungen;
using FwAssist.Helpers.RthLandeplatz;
using FwAssist.Helpers.Schaummittel;
using FwAssist.Helpers.Strahlenschutz;
using FwAssist.Helpers.Zmz;

namespace FwAssist.Acceptance.Tests;

// A helper with several pages shows them as secondary tabs in the same place: at the top, directly
// under the title bar, outside anything that scrolls, every tab visible at 412 dp (#100).
public class TabStripTests
{
    public static TheoryData<string, int> HelpersWithPages => new()
    {
        { DekonPlatzModule.HelperId, 3 },
        { KennzeichnungenModule.HelperId, 6 },
        { StrahlenschutzModule.HelperId, 3 },
        { SchaummittelModule.HelperId, 2 },
        { FunkalphabetModule.HelperId, 3 },
        { RthLandeplatzModule.HelperId, 2 },
        { DokumenteModule.HelperId, 2 },
        { ZmzModule.HelperId, 5 },
    };

    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithPages))]
    public void The_tabs_sit_right_under_the_title_bar_edge_to_edge_and_never_scroll(string helperId, int count)
    {
        var (phone, tabs) = Open(helperId);
        var page = phone.Window.GetVisualDescendants().OfType<ContentControl>().Single(c => c.Name == "Page");

        var topLeft = tabs.TranslatePoint(default, phone.Window) ?? throw new InvalidOperationException("The tabs are not in the window.");
        var pageTop = page.TranslatePoint(default, phone.Window)?.Y ?? throw new InvalidOperationException("The page is not in the window.");

        Assert.True(Math.Abs(topLeft.Y - pageTop) <= 0.5, $"{helperId}: the tabs start at {topLeft.Y}, the page at {pageTop}.");
        Assert.True(Math.Abs(topLeft.X) <= 0.5, $"{helperId}: the tabs start {topLeft.X} px in.");
        Assert.True(Math.Abs(tabs.Bounds.Width - phone.Window.Bounds.Width) <= 0.5, $"{helperId}: the tabs are {tabs.Bounds.Width} wide.");
        Assert.Empty(tabs.GetVisualAncestors().OfType<ScrollViewer>());
        Assert.Equal(count, Tabs(tabs).Count);
    }

    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithPages))]
    public void Every_tab_is_visible_glove_sized_and_its_label_whole(string helperId, int count)
    {
        var (phone, tabs) = Open(helperId);
        var width = phone.Window.Bounds.Width;

        Assert.Equal(412, width, precision: 0);
        Assert.Equal(count, Tabs(tabs).Count);
        foreach (var tab in Tabs(tabs))
        {
            var at = tab.TranslatePoint(default, phone.Window) ?? throw new InvalidOperationException("The tab is not in the window.");
            Assert.True(tab.IsEffectivelyVisible, $"{helperId}: {Label(tab)} is hidden.");
            Assert.True(at.X >= -0.5 && at.X + tab.Bounds.Width <= width + 0.5, $"{helperId}: {Label(tab)} runs off the screen.");
            Assert.True(tab.Bounds.Height >= 48 - 0.5, $"{helperId}: {Label(tab)} is {tab.Bounds.Height} high.");
            Assert.All(
                tab.GetVisualDescendants().OfType<TextBlock>(),
                t => Assert.True(t.TextLayout.WidthIncludingTrailingWhitespace <= t.Bounds.Width + 0.5, $"{helperId}: {t.Text} is cut off."));
            Assert.Equal(Label(tab), Label(tab).ToUpperInvariant());
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithPages))]
    public void A_screen_reader_hears_which_tab_is_selected(string helperId, int count)
    {
        var (_, tabs) = Open(helperId);

        var states = Tabs(tabs).Select(tab =>
        {
            var peer = ControlAutomationPeer.CreatePeerForElement(tab);
            Assert.Equal(AutomationControlType.RadioButton, peer.GetAutomationControlType());
            return Assert.IsAssignableFrom<IToggleProvider>(peer).ToggleState;
        }).ToList();

        Assert.Equal(count, states.Count);
        Assert.Single(states, s => s == ToggleState.On);
    }

    [AvaloniaFact]
    public void The_selected_tab_is_underlined_in_the_signal_colour_and_the_others_are_not()
    {
        var (_, tabs) = Open(DekonPlatzModule.HelperId);

        var underlines = Tabs(tabs).Select(tab => (tab.IsChecked, Brush: tab.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "TabUnderline").BorderBrush)).ToList();

        Assert.All(underlines, u => Assert.Equal(u.IsChecked == true, u.Brush is Avalonia.Media.ISolidColorBrush { Color.A: > 0 }));
    }

    private static (PhoneRender Phone, Border Tabs) Open(string helperId)
    {
        var phone = new PhoneRender();
        phone.Shell.Open(helperId);
        PhoneRender.Settle();
        var tabs = phone.Window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "Tabs");
        return (phone, tabs);
    }

    private static List<RadioButton> Tabs(Border tabs) =>
        [.. tabs.GetVisualDescendants().OfType<RadioButton>().Where(r => r.Classes.Contains("tab"))];

    private static string Label(RadioButton tab) =>
        string.Concat(tab.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
}
