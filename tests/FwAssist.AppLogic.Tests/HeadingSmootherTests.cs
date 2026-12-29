using FwAssist.AppLogic.Services.Location;

namespace FwAssist.AppLogic.Tests;

public class HeadingSmootherTests
{
    private readonly HeadingSmoother _smoother = new();

    [Theory]
    [InlineData(90, 90)]
    [InlineData(-90, 270)]
    [InlineData(360, 0)]
    [InlineData(725, 5)]
    public void The_first_reading_counts_whole_as_a_heading_from_0_up_to_360(double reading, double heading) =>
        Assert.Equal(heading, _smoother.Add(reading), precision: 6);

    [Fact]
    public void Each_further_reading_moves_the_heading_by_a_quarter_of_the_way()
    {
        _smoother.Add(100);

        Assert.Equal(110, _smoother.Add(140), precision: 6);
        Assert.Equal(117.5, _smoother.Add(140), precision: 6);
    }

    [Fact]
    public void Across_north_it_goes_the_short_way_round_in_both_directions()
    {
        _smoother.Add(358);
        Assert.Equal(359, _smoother.Add(2), precision: 6);

        _smoother.Reset();
        _smoother.Add(2);
        Assert.Equal(1, _smoother.Add(358), precision: 6);
    }

    [Fact]
    public void After_a_reset_the_next_reading_counts_whole_again()
    {
        _smoother.Add(100);

        _smoother.Reset();

        Assert.Equal(200, _smoother.Add(200), precision: 6);
    }
}
