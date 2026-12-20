using FwAssist.Core.Map;

namespace FwAssist.Core.Tests;

public class GeoMathTests
{
    private static readonly GeoPoint Marktplatz = new(48.1700, 11.2500);

    [Fact]
    public void A_point_is_no_distance_from_itself() =>
        Assert.Equal(0, GeoMath.Metres(Marktplatz, Marktplatz), precision: 6);

    // One minute of latitude is a nautical mile, 1852 m, to within a few metres.
    [Fact]
    public void One_minute_of_latitude_is_about_a_nautical_mile() =>
        Assert.True(Math.Abs(GeoMath.Metres(Marktplatz, new GeoPoint(48.1700 + (1.0 / 60), 11.2500)) - 1852) < 5);

    [Fact]
    public void The_distance_is_the_same_either_way() =>
        Assert.Equal(GeoMath.Metres(Marktplatz, new GeoPoint(48.2, 11.3)), GeoMath.Metres(new GeoPoint(48.2, 11.3), Marktplatz), precision: 6);

    [Theory]
    [InlineData(0.01, 0, 0)]
    [InlineData(0, 0.01, 90)]
    [InlineData(-0.01, 0, 180)]
    [InlineData(0, -0.01, 270)]
    public void The_bearing_counts_clockwise_from_north(double dLat, double dLon, double expected) =>
        Assert.Equal(expected, GeoMath.Bearing(Marktplatz, new GeoPoint(48.17 + dLat, 11.25 + dLon)), precision: 0);

    [Theory]
    [InlineData(-90, 270)]
    [InlineData(360, 0)]
    [InlineData(725, 5)]
    public void A_turn_is_normalized_to_0_up_to_360(double degrees, double expected) =>
        Assert.Equal(expected, GeoMath.Normalize(degrees), precision: 6);
}
