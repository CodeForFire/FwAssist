using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.Helpers.Stoppuhr;

namespace FwAssist.Acceptance.Tests;

// The shell builds a new view of the overview on every return to it, so where the list was
// scrolled to has to come back from the view model (#152).
public class HomeScrollTests
{
    [AvaloniaFact]
    public void The_overview_keeps_its_place_when_a_helper_is_closed()
    {
        var phone = new PhoneRender();
        var before = Tiles(phone);
        before.Offset = new Vector(0, 300);
        PhoneRender.Settle();
        var place = before.Offset.Y;
        Assert.True(place > 100, "The overview must have scrolled for this test to mean anything.");

        phone.Shell.Open(StoppuhrModule.HelperId);
        PhoneRender.Settle();
        phone.Shell.GoHome();
        PhoneRender.Settle();

        var after = Tiles(phone);
        Assert.NotSame(before, after);
        Assert.Equal(place, after.Offset.Y, precision: 0);
    }

    // A tile tapped while the list still moves: no layout runs between the scroll and the leaving.
    [AvaloniaFact]
    public void The_overview_keeps_a_place_scrolled_to_just_before_leaving()
    {
        var phone = new PhoneRender();
        var before = Tiles(phone);
        before.Offset = new Vector(0, 200);
        PhoneRender.Settle();

        before.Offset = new Vector(0, 120);
        phone.Shell.Open(StoppuhrModule.HelperId);
        PhoneRender.Settle();
        phone.Shell.GoHome();
        PhoneRender.Settle();

        Assert.Equal(120, Tiles(phone).Offset.Y, precision: 0);
    }

    [AvaloniaFact]
    public void The_overview_starts_at_the_top()
    {
        var phone = new PhoneRender();

        Assert.Equal(0, Tiles(phone).Offset.Y, precision: 0);
    }

    private static ScrollViewer Tiles(PhoneRender phone) =>
        phone.Window.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == "Tiles");
}
