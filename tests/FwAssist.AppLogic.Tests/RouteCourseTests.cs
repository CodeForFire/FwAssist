using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core.Map;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.AppLogic.Tests;

public class RouteCourseTests
{
    // East 100 m, then north 50 m to the end of the ways, then 10 m on to the hydrant.
    private static RouteCourse Course => new(new Route([At(0, 0), At(100, 0), At(100, 50)], 150, 10, At(100, 60), [], []));

    [Fact]
    public void The_course_runs_on_to_the_destination_beyond_the_ways() =>
        Assert.Equal(160, Course.Length, precision: 0);

    [Theory]
    [InlineData(40, 0, 40, 0)]
    [InlineData(40, 5, 40, 5)]
    [InlineData(103, 20, 120, 3)]
    [InlineData(100, 58, 158, 0)]
    [InlineData(-10, 0, 0, 10)]
    public void A_position_is_placed_at_the_nearest_point_of_the_course(double x, double y, double along, double off)
    {
        var (a, o) = Course.Project(At(x, y));

        Assert.Equal(along, a, precision: 0);
        Assert.Equal(off, o, precision: 0);
    }

    [Theory]
    [InlineData(25, 25, 0)]
    [InlineData(130, 100, 30)]
    [InlineData(155, 100, 55)]
    public void The_point_along_the_course_turns_with_it(double along, double x, double y) =>
        Assert.True(GeoMath.Metres(Course.At(along), At(x, y)) < 0.5);

    [Fact]
    public void A_point_beyond_either_end_is_held_to_that_end()
    {
        Assert.Equal(At(0, 0), Course.At(-5));
        Assert.Equal(At(100, 60), Course.At(500));
    }

    [Fact]
    public void A_route_whose_ways_end_at_the_destination_adds_no_second_point_there()
    {
        var course = new RouteCourse(new Route([At(0, 0), At(100, 0)], 100, 0, At(100, 0), [], []));

        Assert.Equal(100, course.Length, precision: 0);
        Assert.Equal(At(100, 0), course.At(100));
    }

    [Fact]
    public void A_route_without_ways_is_the_destination_alone()
    {
        var course = new RouteCourse(new Route([], 0, 0, At(100, 0), [], []));

        Assert.Equal(0, course.Length, precision: 3);
        Assert.Equal(At(100, 0), course.At(0));
    }

    [Fact]
    public void A_course_needs_a_point() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new RouteCourse(Array.Empty<GeoPoint>()));
}
