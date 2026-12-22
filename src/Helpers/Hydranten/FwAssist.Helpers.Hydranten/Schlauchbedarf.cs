using FwAssist.Core.Map;

namespace FwAssist.Helpers.Hydranten;

/// <summary>
/// How far a hydrant is from the Einsatzstelle and how many B-Schläuche that takes. The distance
/// is the straight line over the ground, Luftlinie: a hose laid along a street needs more, which
/// is why a figure from it says "Luftlinie" and "mind." on screen. With the pack's road graph the
/// Hydrantenkarte measures the Schlauchweg along the ways instead (<see cref="HydrantRow.WegMetres"/>).
/// </summary>
public static class Schlauchbedarf
{
    /// <summary>One B-Schlauch, in metres.</summary>
    public const int BSchlauchLaenge = 20;

    /// <summary>The great-circle distance between two points in metres (haversine).</summary>
    public static double Metres(GeoPoint from, GeoPoint to) => GeoMath.Metres(from, to);

    /// <summary>How many B-Schläuche cover <paramref name="metres"/>: every started length counts, and no distance is less than none.</summary>
    public static int BSchlaeuche(double metres) =>
        (int)Math.Ceiling(Math.Max(0, metres) / BSchlauchLaenge);
}
