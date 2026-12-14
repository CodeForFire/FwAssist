using FwAssist.AppLogic.Services.Location;

namespace FwAssist.AppLogic.Tests;

public class GeoFixTests
{
    [Fact]
    public void A_fresh_fix_keeps_its_accuracy() =>
        Assert.Equal(5, GeoFix.AccuracyAfter(5, TimeSpan.Zero), precision: 6);

    [Fact]
    public void An_old_fix_grows_by_a_walk_for_every_second_of_its_age() =>
        Assert.Equal(5 + (20 * GeoFix.WalkingMetresPerSecond), GeoFix.AccuracyAfter(5, TimeSpan.FromSeconds(20)), precision: 6);

    [Fact]
    public void A_fix_dated_in_the_future_by_a_clock_change_is_not_made_more_accurate() =>
        Assert.Equal(5, GeoFix.AccuracyAfter(5, TimeSpan.FromSeconds(-10)), precision: 6);
}
