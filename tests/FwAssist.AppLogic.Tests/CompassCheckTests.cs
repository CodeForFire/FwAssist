using FwAssist.AppLogic.Services.Location;

namespace FwAssist.AppLogic.Tests;

public class CompassCheckTests
{
    private readonly CompassCheck _check = new();
    private double _seconds;

    // Android documents −1 for no estimate, Samsung's sensor sends 0 (#262).
    [Theory]
    [InlineData(null)]
    [InlineData(-1f)]
    [InlineData(0f)]
    [InlineData(float.NaN)]
    public void No_estimate_gives_no_accuracy(float? radians)
    {
        _check.Estimate(0.1f);

        _check.Estimate(radians);

        Assert.Null(_check.AccuracyDegrees);
    }

    [Fact]
    public void An_estimate_in_radians_is_the_accuracy_in_degrees()
    {
        _check.Estimate((float)(Math.PI / 12));

        Assert.NotNull(_check.AccuracyDegrees);
        Assert.Equal(15, _check.AccuracyDegrees.Value, precision: 3);
    }

    [Fact]
    public void The_accuracy_moves_a_quarter_of_the_way_with_each_reading()
    {
        _check.Estimate((float)(Math.PI / 18));
        _check.Estimate((float)(Math.PI / 6));

        Assert.NotNull(_check.AccuracyDegrees);
        Assert.Equal(15, _check.AccuracyDegrees.Value, precision: 3);
    }

    [Fact]
    public void An_absurd_estimate_is_at_most_half_a_turn()
    {
        _check.Estimate(float.PositiveInfinity);

        Assert.NotNull(_check.AccuracyDegrees);
        Assert.Equal(180, _check.AccuracyDegrees.Value, precision: 3);
    }

    [Theory]
    [InlineData(-1, CompassCalibration.Unknown)]
    [InlineData(0, CompassCalibration.Poor)]
    [InlineData(1, CompassCalibration.Poor)]
    [InlineData(2, CompassCalibration.Good)]
    [InlineData(3, CompassCalibration.Good)]
    [InlineData(4, CompassCalibration.Unknown)]
    public void Androids_status_becomes_the_calibration(int status, CompassCalibration expected)
    {
        Assert.Equal(CompassCalibration.Unknown, _check.Calibration);

        _check.Status(status);

        Assert.Equal(expected, _check.Calibration);
    }

    // Measured on a Galaxy A54 taken off a laptop: 22° and 6°, steady for 20 s (#262).
    [Fact]
    public void Two_headings_that_stay_apart_while_the_phone_is_still_are_a_poor_compass_whatever_the_status_says()
    {
        _check.Status(3);

        Hold(heading: 22, magnetometer: 6, seconds: 4.8);
        Assert.Equal(CompassCalibration.Good, _check.Calibration);

        Hold(heading: 22, magnetometer: 6, seconds: 0.4);
        Assert.Equal(CompassCalibration.Poor, _check.Calibration);
    }

    [Theory]
    [InlineData(252, 250)]
    [InlineData(1, 359)]
    [InlineData(20, 11)]
    public void Headings_that_agree_say_nothing_also_across_north(double heading, double magnetometer)
    {
        Hold(heading, magnetometer, seconds: 20);

        Assert.Equal(CompassCalibration.Unknown, _check.Calibration);
    }

    [Fact]
    public void A_turning_phone_is_not_compared()
    {
        for (var heading = 0.0; heading < 400; heading += 10)
        {
            Hold(heading, heading - 60, seconds: 1);
        }

        Assert.Equal(CompassCalibration.Unknown, _check.Calibration);
    }

    // The magnetometer's heading repeats an old value for seconds after a turn (#262).
    [Fact]
    public void A_magnetometer_that_catches_up_late_after_a_turn_is_no_disturbance()
    {
        Hold(heading: 0, magnetometer: 0, seconds: 6);
        Hold(heading: 90, magnetometer: 0, seconds: 4);
        Hold(heading: 90, magnetometer: 89, seconds: 6);

        Assert.Equal(CompassCalibration.Unknown, _check.Calibration);
    }

    [Fact]
    public void A_disturbed_compass_stays_poor_while_moving_and_until_the_headings_agree_again()
    {
        Hold(heading: 22, magnetometer: 6, seconds: 6);

        Hold(heading: 60, magnetometer: 60, seconds: 2);
        Assert.Equal(CompassCalibration.Poor, _check.Calibration);

        Hold(heading: 120, magnetometer: 112, seconds: 6);
        Assert.Equal(CompassCalibration.Poor, _check.Calibration);

        Hold(heading: 200, magnetometer: 198, seconds: 6);
        Assert.Equal(CompassCalibration.Unknown, _check.Calibration);
    }

    // Around half a turn apart the short way round changes sides with every shake of the hand.
    [Fact]
    public void Headings_pointing_opposite_ways_do_not_cancel_out()
    {
        for (var reading = 0; reading < 15; reading++)
        {
            Hold(heading: 179, magnetometer: 0, seconds: 0.2);
            Hold(heading: 181, magnetometer: 0, seconds: 0.2);
        }

        Assert.Equal(CompassCalibration.Poor, _check.Calibration);
    }

    // A phone lying still for minutes: what was read long ago must not outweigh what is read now.
    [Fact]
    public void Only_the_last_seconds_count_however_long_the_phone_has_been_still()
    {
        Hold(heading: 0, magnetometer: -2, seconds: 60);
        Hold(heading: 4.5, magnetometer: -6.5, seconds: 11);
        Assert.Equal(CompassCalibration.Poor, _check.Calibration);

        Hold(heading: 4.5, magnetometer: -6.5, seconds: 600);
        Hold(heading: 0, magnetometer: -2, seconds: 11);
        Assert.Equal(CompassCalibration.Unknown, _check.Calibration);
    }

    [Fact]
    public void After_an_interruption_the_comparison_starts_anew_and_the_finding_stands()
    {
        Hold(heading: 0, magnetometer: 0, seconds: 4);
        _check.Interrupt();
        _seconds += 60;
        _check.Heading(22, At);
        Hold(heading: 22, magnetometer: 6, seconds: 4);
        Assert.Equal(CompassCalibration.Unknown, _check.Calibration);

        Hold(heading: 22, magnetometer: 6, seconds: 2);
        Assert.Equal(CompassCalibration.Poor, _check.Calibration);

        _check.Interrupt();
        Assert.Equal(CompassCalibration.Poor, _check.Calibration);
    }

    [Fact]
    public void Without_a_magnetometer_heading_nothing_is_compared()
    {
        for (; _seconds < 20; _seconds++)
        {
            _check.Heading(22, At);
        }

        Assert.Equal(CompassCalibration.Unknown, _check.Calibration);
    }

    private TimeSpan At => TimeSpan.FromSeconds(_seconds);

    // Five readings a second, about what the sensors give.
    private void Hold(double heading, double magnetometer, double seconds)
    {
        for (var reading = 0; reading < (int)Math.Round(seconds * 5); reading++)
        {
            _check.Magnetometer(magnetometer);
            _check.Heading(heading, At);
            _seconds += 0.2;
        }
    }
}
