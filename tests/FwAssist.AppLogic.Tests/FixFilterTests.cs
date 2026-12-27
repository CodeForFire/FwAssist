using FwAssist.AppLogic.Services.Location;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public class FixFilterTests
{
    private readonly FakeTimeProvider _time = new();

    private static GeoFix? Take(FixFilter filter, double accuracy, double latitude = 48.1, TimeSpan age = default, bool isEarlier = false) =>
        filter.Take(latitude, 11.5, accuracy, age, isEarlier);

    [Fact]
    public void A_fix_is_handed_on_with_its_position_and_the_time_it_came()
    {
        var filter = new FixFilter(_time);
        Assert.Null(filter.Last);

        var fix = Take(filter, 5, isEarlier: true);

        Assert.NotNull(fix);
        Assert.Equal(48.1, fix.Position.Latitude, precision: 6);
        Assert.Equal(11.5, fix.Position.Longitude, precision: 6);
        Assert.Equal(5, fix.AccuracyMetres, precision: 6);
        Assert.Equal(_time.GetUtcNow(), fix.Time);
        Assert.True(fix.IsEarlier);
        Assert.Same(fix, filter.Last);
    }

    [Fact]
    public void A_less_accurate_fix_does_not_replace_a_better_one_of_a_moment_ago()
    {
        var filter = new FixFilter(_time);
        var good = Take(filter, 5);
        _time.Advance(TimeSpan.FromSeconds(4.9));

        Assert.Null(Take(filter, 40));

        Assert.Same(good, filter.Last);
    }

    [Fact]
    public void A_better_fix_is_old_after_five_seconds_and_any_other_replaces_it()
    {
        var filter = new FixFilter(_time);
        Take(filter, 5);
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.NotNull(Take(filter, 40));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(3)]
    public void A_fix_at_least_as_accurate_is_handed_on_at_once(double accuracy)
    {
        var filter = new FixFilter(_time);
        Take(filter, 5);

        Assert.NotNull(Take(filter, accuracy));
    }

    [Fact]
    public void A_fix_taken_a_while_ago_counts_as_less_accurate()
    {
        var filter = new FixFilter(_time);
        Take(filter, 6);

        Assert.Null(Take(filter, 5, age: TimeSpan.FromSeconds(20)));
    }

    [Fact]
    public void A_position_that_is_none_is_dropped_and_the_last_one_kept()
    {
        var filter = new FixFilter(_time);
        var good = Take(filter, 5);

        Assert.Null(Take(filter, 1, latitude: 91));

        Assert.Same(good, filter.Last);
    }
}
