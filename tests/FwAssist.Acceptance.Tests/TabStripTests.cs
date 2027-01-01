using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Helpers.Baustoffe;
using FwAssist.Helpers.DekonPlatz;
using FwAssist.Helpers.Dokumente;
using FwAssist.Helpers.Elektro;
using FwAssist.Helpers.Erstmassnahmen;
using FwAssist.Helpers.Funkalphabet;
using FwAssist.Helpers.Kennzeichnungen;
using FwAssist.Helpers.Motorsaege;
using FwAssist.Helpers.RthLandeplatz;
using FwAssist.Helpers.Sandsack;
using FwAssist.Helpers.Schaummittel;
using FwAssist.Helpers.Schneelast;
using FwAssist.Helpers.Seilwinde;
using FwAssist.Helpers.Strahlenschutz;
using FwAssist.Helpers.Tuis;
using FwAssist.Helpers.Wasserfoerderung;
using FwAssist.Helpers.Zmz;
using FwAssist.Ui.Controls;

namespace FwAssist.Acceptance.Tests;

// A helper with several pages shows them as secondary tabs in the same place: at the top, directly
// under the title bar, outside anything that scrolls, every tab visible at 412 dp (#100). So does
// Einstellungen (#247).
public class TabStripTests
{
    // Not a helper's Id: Open takes it for Einstellungen.
    private const string Einstellungen = "einstellungen";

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
        { TuisModule.HelperId, 3 },
        { ErstmassnahmenModule.HelperId, 3 },
        { BaustoffeModule.HelperId, 4 },
        { SandsackModule.HelperId, 2 },
        { SchneelastModule.HelperId, 3 },
        { SeilwindeModule.HelperId, 2 },
        { WasserfoerderungModule.HelperId, 2 },
        { MotorsaegeModule.HelperId, 6 },
        { ElektroModule.HelperId, 7 },
        { Einstellungen, 4 },
    };

    public static TheoryData<string, int, int, int> HelpersWithPagesOnATablet
    {
        get
        {
            var data = new TheoryData<string, int, int, int>();
            foreach (var (helperId, count) in HelpersWithPages.Select(row => row.Data))
            {
                data.Add(helperId, count, 800, 1280);
                data.Add(helperId, count, 1280, 800);
            }

            return data;
        }
    }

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

    // On a tablet three columns cost Elektro three rows for seven tabs that fit one (#335).
    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithPagesOnATablet))]
    public void On_a_tablet_every_strip_takes_one_row(string helperId, int count, int width, int height)
    {
        var (phone, tabs) = Open(helperId, width, height: height);
        phone.Capture($"tabs-{width}-{helperId}.png");

        Assert.Equal(count, Tabs(tabs).Count);
        Assert.Single(Tabs(tabs).Select(t => Math.Round(t.Bounds.Top)).Distinct());
        AssertLabelsAreWhole(helperId, tabs);
    }

    // With Android's font size at 130 % a strip may need a second row again, but no label breaks.
    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithPagesOnATablet))]
    public void On_a_tablet_with_larger_text_no_label_breaks_inside_a_word(string helperId, int count, int width, int height)
    {
        var (phone, tabs) = Open(helperId, width, systemScale: 1.3, height: height, textSize: TextSize.Mittel);
        phone.Capture($"tabs-{width}-130-{helperId}.png");

        Assert.Equal(count, Tabs(tabs).Count);
        AssertLabelsAreWhole(helperId, tabs);
    }

    // At SCHRIFTGRÖSSE GROSS with Android's font size at 200 % on a 320 dp phone a strip that keeps
    // its columns breaks "FLUGUNFALL" into "FLUGUN" and "FALL" and loses letters. It takes fewer
    // columns instead, so every label is whole and breaks only between words (#200).
    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithPages))]
    public void At_the_largest_text_on_a_320_dp_phone_no_label_breaks_inside_a_word(string helperId, int count)
    {
        var (phone, tabs) = Open(helperId, width: 320, systemScale: 2.0);

        Assert.Equal(count, Tabs(tabs).Count);
        foreach (var tab in Tabs(tabs))
        {
            var at = tab.TranslatePoint(default, phone.Window) ?? throw new InvalidOperationException("The tab is not in the window.");
            Assert.True(at.X >= -0.5 && at.X + tab.Bounds.Width <= 320 + 0.5, $"{helperId}: {Label(tab)} runs off the screen.");
            Assert.True(tab.Bounds.Height >= 48 - 0.5, $"{helperId}: {Label(tab)} is {tab.Bounds.Height} high.");
        }

        AssertLabelsAreWhole(helperId, tabs);
        phone.Capture($"tabs-320-200-{helperId}.png");
    }

    // The same size cut "Kennzeichnungen" off in the title bar. A title that does not fit is made
    // smaller until it does, rather than losing its end (#200).
    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithPages))]
    public void At_the_largest_text_on_a_320_dp_phone_the_title_is_whole(string helperId, int count)
    {
        var (phone, _) = Open(helperId, width: 320, systemScale: 2.0);
        var title = phone.Window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PageTitle");

        // Where the title's end lands on the screen, after any scaling between it and the window.
        var right = title.TranslatePoint(new Point(title.Bounds.Width, 0), phone.Window)?.X
            ?? throw new InvalidOperationException("The title is not in the window.");

        Assert.True(count > 0);
        Assert.True(
            title.TextLayout.WidthIncludingTrailingWhitespace <= title.Bounds.Width + 0.5,
            $"{helperId}: {title.Text} needs {title.TextLayout.WidthIncludingTrailingWhitespace} but has {title.Bounds.Width}.");
        Assert.True(right <= 320 + 0.5, $"{helperId}: {title.Text} ends at {right}.");
    }

    // A row is as tall as its own tallest tab, not the tallest in the strip: one label wrapping onto
    // a second line used to make every tab two lines high, so "GHS" and "ROHR" stood in empty space.
    [AvaloniaFact]
    public void A_row_of_short_labels_is_not_as_tall_as_a_row_whose_label_wraps()
    {
        var tabs = new[] { "GHS", "ROHR", "TAG", "SEHR LANGE BESCHRIFTUNG MIT VIELEN WÖRTERN" }
            .Select(text => new RadioButton { Content = text, Classes = { "tab" }, GroupName = "Probe" })
            .ToList();
        var grid = new TabGrid { Columns = 2 };
        grid.Children.AddRange(tabs);
        var window = new Window { Content = grid, Width = 320, Height = 600 };
        window.Show();
        PhoneRender.Settle();

        Assert.Equal(tabs[0].Bounds.Height, tabs[1].Bounds.Height, precision: 1);
        Assert.Equal(tabs[2].Bounds.Height, tabs[3].Bounds.Height, precision: 1);
        Assert.True(tabs[0].Bounds.Height >= 48 - 0.5, $"The first row is {tabs[0].Bounds.Height} high.");
        Assert.True(
            tabs[0].Bounds.Height < tabs[3].Bounds.Height - 1,
            $"The row of short labels is {tabs[0].Bounds.Height} high, the wrapping row {tabs[3].Bounds.Height}.");
        Assert.True(Math.Abs(tabs[2].Bounds.Top - tabs[0].Bounds.Bottom) <= 0.5, "The second row does not start where the first ends.");
    }

    [Theory]
    [InlineData(5, 3, 412, 100, 3)]
    [InlineData(5, 3, 320, 150, 2)]
    [InlineData(6, 3, 320, 200, 1)]
    [InlineData(2, 3, 412, 100, 2)]
    [InlineData(3, 3, 300, 100, 3)]
    [InlineData(3, 3, 299, 100, 2)]
    [InlineData(4, 0, 412, 100, 1)]
    public void A_strip_drops_a_column_until_the_widest_word_fits(int count, int columns, double width, double widestWord, int expected) =>
        Assert.Equal(expected, TabGrid.ColumnsFor(count, columns, width, widestWord));

    // Buttons in a TabGrid keep a gap between them, and the gap counts against the width (#252).
    [Theory]
    [InlineData(2, 2, 211, 100, 12, 1)]
    [InlineData(2, 2, 212, 100, 12, 2)]
    [InlineData(2, 2, 212, 100, 0, 2)]
    [InlineData(3, 3, 316, 100, 8, 3)]
    [InlineData(3, 3, 315, 100, 8, 2)]
    public void The_gap_between_cells_counts_against_the_width(int count, int columns, double width, double widestWord, double spacing, int expected) =>
        Assert.Equal(expected, TabGrid.ColumnsFor(count, columns, width, widestWord, spacing));

    [Theory]
    [InlineData("FLUGUNFALL", new[] { "FLUGUNFALL" })]
    [InlineData("DIN 2022", new[] { "DIN", "2022" })]
    [InlineData("UN-NUMMER", new[] { "UN-", "NUMMER" })]
    [InlineData("MAX. MÖGLICHES VOLUMEN", new[] { "MAX.", "MÖGLICHES", "VOLUMEN" })]
    [InlineData("A  B-", new[] { "A", "B-" })]
    public void A_label_may_break_after_a_space_or_a_hyphen_and_nowhere_else(string text, string[] words) =>
        Assert.Equal(words, TabGrid.Words(text));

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

    private static (PhoneRender Phone, Border Tabs) Open(string helperId, double? width = null, double? systemScale = null, double? height = null, TextSize textSize = TextSize.Gross)
    {
        var phone = new PhoneRender();
        if (width is { } w)
        {
            phone.Window.Width = w;
        }

        if (height is { } h)
        {
            phone.Window.Height = h;
        }

        if (systemScale is { } scale)
        {
            phone.Shell.TextSize.Selected = textSize;
            phone.Shell.TextSize.SystemScale = scale;
        }

        if (helperId == Einstellungen)
        {
            phone.Shell.Home.OpenSettingsCommand.Execute(null);
        }
        else
        {
            phone.Shell.Open(helperId);
        }

        PhoneRender.Settle();
        var tabs = phone.Window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "Tabs");
        return (phone, tabs);
    }

    private static void AssertLabelsAreWhole(string helperId, Border tabs)
    {
        foreach (var text in tabs.GetVisualDescendants().OfType<TextBlock>())
        {
            Assert.True(
                text.TextLayout.WidthIncludingTrailingWhitespace <= text.Bounds.Width + 0.5,
                $"{helperId}: {text.Text} needs {text.TextLayout.WidthIncludingTrailingWhitespace} but has {text.Bounds.Width}.");
            Assert.True(
                text.TextLayout.Height <= text.Bounds.Height + 0.5,
                $"{helperId}: {text.Text} needs {text.TextLayout.Height} high but has {text.Bounds.Height}.");
            var label = text.Text ?? string.Empty;
            Assert.All(
                text.TextLayout.TextLines.Skip(1),
                line => Assert.True(
                    line.FirstTextSourceIndex > 0 && label[line.FirstTextSourceIndex - 1] is ' ' or '-',
                    $"{helperId}: {label} breaks inside a word at {line.FirstTextSourceIndex}."));
        }
    }

    private static List<RadioButton> Tabs(Border tabs) =>
        [.. tabs.GetVisualDescendants().OfType<RadioButton>().Where(r => r.Classes.Contains("tab"))];

    private static string Label(RadioButton tab) =>
        string.Concat(tab.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
}
