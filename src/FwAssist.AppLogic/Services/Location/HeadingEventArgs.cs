namespace FwAssist.AppLogic.Services.Location;

/// <summary>A new heading from <see cref="ICompass.HeadingChanged"/>, and how far it can be trusted.</summary>
public sealed class HeadingEventArgs(
    double degrees,
    double? accuracyDegrees = null,
    CompassCalibration calibration = CompassCalibration.Unknown) : EventArgs
{
    /// <summary>Degrees clockwise from true north, 0 up to 360.</summary>
    public double Degrees { get; } = degrees;

    /// <summary>How far off the heading may be, in degrees; null when the phone gives no estimate.</summary>
    public double? AccuracyDegrees { get; } = accuracyDegrees;

    /// <summary>Whether the compass can be trusted, apart from the estimate.</summary>
    public CompassCalibration Calibration { get; } = calibration;
}
