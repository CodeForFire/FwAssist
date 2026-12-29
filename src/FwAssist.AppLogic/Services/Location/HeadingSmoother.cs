namespace FwAssist.AppLogic.Services.Location;

/// <summary>
/// Steadies the compass's heading in a shaking hand: each reading moves it by a part of the way,
/// the short way round, so 359° and 1° average to 0°, not 180°.
/// </summary>
public sealed class HeadingSmoother
{
    // How much of each new reading goes into the heading.
    private const double Smoothing = 0.25;

    private double? _smoothed;

    /// <summary>Forgets the readings so far: the next one counts whole.</summary>
    public void Reset() => _smoothed = null;

    /// <summary>The heading after one more reading, in degrees from 0 up to 360.</summary>
    public double Add(double degrees)
    {
        var heading = _smoothed is { } previous
            ? Normalize(previous + (Smoothing * Math.IEEERemainder(degrees - previous, 360)))
            : Normalize(degrees);
        _smoothed = heading;
        return heading;
    }

    private static double Normalize(double degrees)
    {
        var turn = degrees % 360;
        return turn < 0 ? turn + 360 : turn;
    }
}
