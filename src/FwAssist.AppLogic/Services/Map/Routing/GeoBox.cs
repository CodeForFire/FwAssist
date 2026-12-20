using FwAssist.Core.Map;

namespace FwAssist.AppLogic.Services.Map.Routing;

/// <summary>The window of the road graph a route is computed in, in WGS84 degrees.</summary>
public sealed record GeoBox(double West, double South, double East, double North)
{
    // Metres per degree of latitude on the sphere GeoMath measures on, so a box of 2 km is 2 km by it.
    private const double MetresPerDegree = GeoMath.EarthRadiusMetres * Math.PI / 180;

    /// <summary>The square of <paramref name="metres"/> to every side of <paramref name="centre"/>.</summary>
    public static GeoBox Around(GeoPoint centre, double metres)
    {
        ArgumentNullException.ThrowIfNull(centre);
        var dLat = metres / MetresPerDegree;
        var dLon = metres / (MetresPerDegree * Math.Max(Math.Cos(centre.Latitude * Math.PI / 180), 0.01));
        return new GeoBox(
            Math.Max(centre.Longitude - dLon, -180),
            Math.Max(centre.Latitude - dLat, -90),
            Math.Min(centre.Longitude + dLon, 180),
            Math.Min(centre.Latitude + dLat, 90));
    }

    /// <summary>The box around both points, with <paramref name="marginMetres"/> to spare beyond each.</summary>
    public static GeoBox Spanning(GeoPoint a, GeoPoint b, double marginMetres)
    {
        var first = Around(a, marginMetres);
        var second = Around(b, marginMetres);
        return new GeoBox(
            Math.Min(first.West, second.West),
            Math.Min(first.South, second.South),
            Math.Max(first.East, second.East),
            Math.Max(first.North, second.North));
    }

    /// <summary>The longer side of the box, in metres.</summary>
    public double SpanMetres => Math.Max(
        GeoMath.Metres(new GeoPoint(South, West), new GeoPoint(North, West)),
        GeoMath.Metres(new GeoPoint((South + North) / 2, West), new GeoPoint((South + North) / 2, East)));

    public bool Contains(GeoPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        return point.Latitude >= South && point.Latitude <= North && point.Longitude >= West && point.Longitude <= East;
    }
}
