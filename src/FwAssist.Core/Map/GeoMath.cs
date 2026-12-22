namespace FwAssist.Core.Map;

/// <summary>Distances and bearings on the globe, for everything that measures or guides on the map.</summary>
public static class GeoMath
{
    /// <summary>The mean radius of the earth (IUGG), in metres.</summary>
    public const double EarthRadiusMetres = 6_371_000;

    /// <summary>The great-circle distance between two points in metres (haversine).</summary>
    public static double Metres(GeoPoint from, GeoPoint to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        var lat1 = Radians(from.Latitude);
        var lat2 = Radians(to.Latitude);
        var dLat = lat2 - lat1;
        var dLon = Radians(to.Longitude - from.Longitude);
        var h = (Math.Sin(dLat / 2) * Math.Sin(dLat / 2)) + (Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2));
        return 2 * EarthRadiusMetres * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    /// <summary>
    /// The initial great-circle bearing from <paramref name="from"/> to <paramref name="to"/>, in
    /// degrees clockwise from true north, 0 up to 360.
    /// </summary>
    public static double Bearing(GeoPoint from, GeoPoint to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        var lat1 = Radians(from.Latitude);
        var lat2 = Radians(to.Latitude);
        var dLon = Radians(to.Longitude - from.Longitude);
        var y = Math.Sin(dLon) * Math.Cos(lat2);
        var x = (Math.Cos(lat1) * Math.Sin(lat2)) - (Math.Sin(lat1) * Math.Cos(lat2) * Math.Cos(dLon));
        return Normalize(Math.Atan2(y, x) * 180 / Math.PI);
    }

    /// <summary><paramref name="degrees"/> as a turn from 0 up to 360, whichever way round it was counted.</summary>
    public static double Normalize(double degrees)
    {
        var turn = degrees % 360;
        return turn < 0 ? turn + 360 : turn;
    }

    private static double Radians(double degrees) => degrees * Math.PI / 180;
}
