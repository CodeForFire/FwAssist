namespace FwAssist.AppLogic.Services.Location;

/// <summary>
/// Judges how far the heading can be trusted, from the three signals Android gives: the estimate in
/// each rotation-vector reading, the calibration status, and the heading of the magnetometer alone.
/// Some phones, such as the Galaxy A54, never fill in the estimate; there the last one is what shows
/// a compass bent by metal, because the two headings then stay apart while the phone is held still
/// (#262). It only warns: which of the two is right is not known.
/// </summary>
public sealed class CompassCheck
{
    /// <summary>The two headings this far apart, in degrees, while the phone is still: the compass is disturbed.</summary>
    public const double DisturbedDegrees = 10;

    /// <summary>A disturbed compass counts as good again only below this, so a difference around the limit does not flicker.</summary>
    public const double SettledDegrees = 7;

    /// <summary>A phone whose headings stay within this many degrees is held still; a hand shakes by a few.</summary>
    public const double StillDegrees = 5;

    /// <summary>
    /// Held still this long before the headings are compared. The magnetometer's heading follows a
    /// turn seconds late, so comparing sooner finds a difference that is only the delay.
    /// </summary>
    public static readonly TimeSpan StillFor = TimeSpan.FromSeconds(5);

    // How much of each new estimate goes into the figure, as for the heading itself.
    private const double Smoothing = 0.25;

    private CompassCalibration _status;
    private bool _disturbed;
    private double? _magnetometer;

    // Where the phone has been held still since, and the differences summed up there.
    private (TimeSpan Since, double Heading, double Magnetometer)? _still;
    private double _sum;
    private int _count;

    /// <summary>How far off the heading may be, in degrees, smoothed; null when the phone gives no estimate.</summary>
    public double? AccuracyDegrees { get; private set; }

    /// <summary>A disturbed compass is poor whatever the phone's own status says.</summary>
    public CompassCalibration Calibration => _disturbed ? CompassCalibration.Poor : _status;

    /// <summary>
    /// The sensors paused, as in the background: the comparison starts anew, because the phone may
    /// have been carried on meanwhile. What was found out stands until it is checked again.
    /// </summary>
    public void Interrupt()
    {
        _magnetometer = null;
        _still = null;
    }

    /// <summary>
    /// The estimate of a rotation-vector reading, in radians. Android documents −1 for none, but
    /// Samsung's sensor fills in 0, so neither is an estimate; null is a reading without the value.
    /// </summary>
    public void Estimate(float? radians)
    {
        if (radians is not > 0)
        {
            AccuracyDegrees = null;
            return;
        }

        var degrees = Math.Min(radians.Value * 180.0 / Math.PI, 180);
        AccuracyDegrees = AccuracyDegrees is { } previous ? previous + (Smoothing * (degrees - previous)) : degrees;
    }

    /// <summary>Android's <c>SensorStatus</c>: 0 unreliable, 1 low, 2 medium, 3 high; anything else says nothing.</summary>
    public void Status(int sensorStatus) => _status = sensorStatus switch
    {
        0 or 1 => CompassCalibration.Poor,
        2 or 3 => CompassCalibration.Good,
        _ => CompassCalibration.Unknown,
    };

    /// <summary>The heading of the magnetometer without the gyroscope, in degrees from magnetic north.</summary>
    public void Magnetometer(double degrees) => _magnetometer = degrees;

    /// <summary>The heading the arrow uses, in degrees from magnetic north, and when it was read.</summary>
    public void Heading(double degrees, TimeSpan at)
    {
        if (_magnetometer is not { } magnetometer)
        {
            return;
        }

        if (_still is not { } still
            || Math.Abs(Difference(degrees, still.Heading)) > StillDegrees
            || Math.Abs(Difference(magnetometer, still.Magnetometer)) > StillDegrees)
        {
            // Moving: what was found out last stands until the phone is still again.
            _still = still = (at, degrees, magnetometer);
            _sum = 0;
            _count = 0;
        }

        // Counted on from where the stretch began: half a turn apart, the short way round alone would
        // change sides with every shake, and the differences would cancel out.
        _sum += Difference(still.Heading, still.Magnetometer)
            + Difference(degrees, still.Heading)
            - Difference(magnetometer, still.Magnetometer);
        _count++;
        if (at - still.Since >= StillFor)
        {
            // Each stretch is judged on its own, so an old one never outweighs what is read now.
            var apart = Math.Abs(_sum / _count);
            _disturbed = _disturbed ? apart >= SettledDegrees : apart > DisturbedDegrees;
            _still = null;
        }
    }

    // The short way round, so 359° and 1° are 2° apart.
    private static double Difference(double a, double b) => Math.IEEERemainder(a - b, 360);
}
