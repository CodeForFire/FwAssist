using FwAssist.Core.Map;

namespace FwAssist.AppLogic.Services.Location;

/// <summary>Where the phone is, as its location service last said.</summary>
/// <param name="Position">The position, WGS84.</param>
/// <param name="AccuracyMetres">How far off it may be, in metres (68 % radius, as Android reports it).</param>
/// <param name="Time">When the fix arrived, by the app's clock.</param>
/// <param name="IsEarlier">
/// The phone was there before it was asked, up to half a minute ago. That will do to show the map
/// around it, not to pin a vehicle that was still driving then.
/// </param>
public sealed record GeoFix(GeoPoint Position, double AccuracyMetres, DateTimeOffset Time, bool IsEarlier = false)
{
    /// <summary>A brisk walk, in metres per second: how far the phone may have gone since an old fix.</summary>
    public const double WalkingMetresPerSecond = 1.5;

    /// <summary>
    /// The accuracy of a fix taken <paramref name="age"/> ago, as it stands now: the phone may have
    /// been carried on since, out of the building it was in, so the circle grows at walking pace.
    /// </summary>
    public static double AccuracyAfter(double accuracyMetres, TimeSpan age) =>
        accuracyMetres + (Math.Max(age.TotalSeconds, 0) * WalkingMetresPerSecond);
}
