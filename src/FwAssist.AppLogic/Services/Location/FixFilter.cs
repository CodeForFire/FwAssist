using FwAssist.Core.Map;

namespace FwAssist.AppLogic.Services.Location;

/// <summary>
/// Chooses between the positions a phone reports from several sources: a less accurate one, such as
/// the network's, does not replace a better one, such as the GPS's, of a moment ago.
/// </summary>
public sealed class FixFilter
{
    private static readonly TimeSpan KeepBetterFor = TimeSpan.FromSeconds(5);

    private readonly TimeProvider _time;

    public FixFilter(TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        _time = time;
    }

    /// <summary>The last fix handed on; null before the first.</summary>
    public GeoFix? Last { get; private set; }

    /// <summary>
    /// The fix to hand on, or null to keep the last one. One taken <paramref name="age"/> ago counts
    /// as less accurate by the way walked since.
    /// </summary>
    public GeoFix? Take(double latitude, double longitude, double accuracyMetres, TimeSpan age, bool isEarlier)
    {
        if (GeoPoint.TryCreate(latitude, longitude) is not { } position)
        {
            return null;
        }

        var accuracy = GeoFix.AccuracyAfter(accuracyMetres, age);
        var now = _time.GetUtcNow();
        if (Last is { } last && accuracy > last.AccuracyMetres && now - last.Time < KeepBetterFor)
        {
            return null;
        }

        Last = new GeoFix(position, accuracy, now, isEarlier);
        return Last;
    }
}
