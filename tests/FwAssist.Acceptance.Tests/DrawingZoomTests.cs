using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Helpers.DekonPlatz;
using FwAssist.Helpers.RthLandeplatz;
using FwAssist.Ui.Controls;

namespace FwAssist.Acceptance.Tests;

// The labels of a drawing stand at fixed places, so they cannot grow on their own. The whole
// drawing grows with SCHRIFTGRÖSSE and Android's font size instead, and scrolls sideways once it
// is wider than the page (#129).
public class DrawingZoomTests
{
    public static TheoryData<string> HelpersWithDrawings => new()
    {
        RthLandeplatzModule.HelperId,
        DekonPlatzModule.HelperId,
    };

    private static List<DrawingScroller> Open(string helperId, TextSize size, double systemScale = 1.0)
    {
        var phone = new PhoneRender();
        phone.Shell.TextSize.Selected = size;
        phone.Shell.TextSize.SystemScale = systemScale;
        phone.Shell.Open(helperId);
        if (phone.Shell.Current is DekonPlatzViewModel dekon)
        {
            // Stufe I has no drawing.
            dekon.IsStufeZwei = true;
        }

        PhoneRender.Settle();

        // Not every section has a drawing.
        var scrollers = phone.Window.GetVisualDescendants().OfType<DrawingScroller>()
            .Where(s => s.Content is ItemsControl { ItemCount: > 0 })
            .ToList();
        Assert.NotEmpty(scrollers);
        return scrollers;
    }

    // What a drawing is fitted into at MITTEL: the page, or the scroller's FitWidth on a wide screen.
    private static double Fitted(DrawingScroller scroller) => Math.Min(scroller.Viewport.Width, scroller.FitWidth);

    // A drawing is a UserControl of its own; the scroll bars have parts that are not.
    private static double DrawingWidth(DrawingScroller scroller) =>
        scroller.GetVisualDescendants().OfType<UserControl>().First().Bounds.Width;

    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithDrawings))]
    public void At_MITTEL_a_drawing_fits_the_page_and_does_not_scroll(string helperId)
    {
        Assert.All(Open(helperId, TextSize.Mittel), scroller =>
        {
            Assert.Equal(Fitted(scroller), DrawingWidth(scroller), precision: 0);
            Assert.True(scroller.Extent.Width <= scroller.Viewport.Width + 0.5, $"the drawings are {scroller.Extent.Width} wide in {scroller.Viewport.Width}");
        });
    }

    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithDrawings))]
    public void At_GROSS_a_drawing_is_a_quarter_larger_and_scrolls_sideways_on_a_phone(string helperId)
    {
        Assert.All(Open(helperId, TextSize.Gross), scroller =>
        {
            Assert.Equal(Fitted(scroller) * 1.25, DrawingWidth(scroller), precision: 0);

            // On a screen wider than the enlarged drawing there is nothing to scroll.
            var overflows = Fitted(scroller) * 1.25 > scroller.Viewport.Width + 1;
            Assert.Equal(overflows, scroller.Extent.Width > scroller.Viewport.Width + 1);
        });
    }

    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithDrawings))]
    public void Androids_font_size_enlarges_a_drawing_too(string helperId)
    {
        Assert.All(Open(helperId, TextSize.Mittel, systemScale: 2.0), scroller =>
            Assert.Equal(Fitted(scroller) * 2, DrawingWidth(scroller), precision: 0));
    }

    // KLEIN makes the page's text smaller, never a drawing: its labels are small as they are.
    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithDrawings))]
    public void At_KLEIN_a_drawing_keeps_its_size(string helperId)
    {
        Assert.All(Open(helperId, TextSize.Klein), scroller =>
            Assert.Equal(Fitted(scroller), DrawingWidth(scroller), precision: 0));
    }

    // An empty scroller is still wider than the page at GROSS and would show a scroll bar over nothing.
    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithDrawings))]
    public void A_section_without_a_drawing_shows_no_scroller(string helperId)
    {
        var phone = new PhoneRender();
        phone.Shell.TextSize.Selected = TextSize.Gross;
        phone.Shell.Open(helperId);
        PhoneRender.Settle();

        var empty = phone.Window.GetVisualDescendants().OfType<DrawingScroller>()
            .Where(s => s.Content is ItemsControl { ItemCount: 0 })
            .ToList();

        Assert.NotEmpty(empty);
        Assert.All(empty, s => Assert.False(s.IsVisible));
    }
}
