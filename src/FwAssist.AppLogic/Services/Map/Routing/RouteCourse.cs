using FwAssist.Core.Map;

namespace FwAssist.AppLogic.Services.Map.Routing;

/// <summary>
/// A route's course as a line to follow, from its start to <see cref="Route.Ziel"/>, the last
/// straight stretch included: where a position lies along it, how far it is off it, and the point
/// a given distance along it. What guides along a route, on foot or by vehicle, measures with this.
/// </summary>
public sealed class RouteCourse
{
    // Metres per degree of latitude on GeoMath's sphere; with the cosine of the latitude for longitude.
    private const double MetresPerDegree = GeoMath.EarthRadiusMetres * Math.PI / 180;

    private readonly GeoPoint[] _points;
    private readonly double[] _along;

    public RouteCourse(Route route)
        : this(Course(route))
    {
    }

    /// <param name="points">The course from its start to its end; at least one point.</param>
    public RouteCourse(IReadOnlyList<GeoPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentOutOfRangeException.ThrowIfZero(points.Count);
        _points = [.. points];
        _along = new double[_points.Length];
        for (var i = 1; i < _points.Length; i++)
        {
            _along[i] = _along[i - 1] + GeoMath.Metres(_points[i - 1], _points[i]);
        }
    }

    /// <summary>The whole length, in metres.</summary>
    public double Length => _along[^1];

    /// <summary>
    /// Where <paramref name="position"/> lies along the course: the metres from the start to the
    /// nearest point of it, and how far off that point the position is.
    /// </summary>
    public (double Along, double Off) Project(GeoPoint position)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (_points.Length == 1)
        {
            return (0, GeoMath.Metres(position, _points[0]));
        }

        var cosLat = Math.Cos(position.Latitude * Math.PI / 180);
        var best = (Along: 0.0, Off: double.PositiveInfinity);
        for (var i = 0; i + 1 < _points.Length; i++)
        {
            var (ax, ay) = Local(position, _points[i], cosLat);
            var (bx, by) = Local(position, _points[i + 1], cosLat);
            var (sx, sy) = (bx - ax, by - ay);
            var squared = (sx * sx) + (sy * sy);
            var t = squared > 0 ? Math.Clamp(-((ax * sx) + (ay * sy)) / squared, 0, 1) : 0;
            var off = Math.Sqrt(Math.Pow(ax + (t * sx), 2) + Math.Pow(ay + (t * sy), 2));
            if (off < best.Off)
            {
                best = (_along[i] + (t * (_along[i + 1] - _along[i])), off);
            }
        }

        return best;
    }

    /// <summary>The point <paramref name="along"/> metres from the start, held to the course's two ends.</summary>
    public GeoPoint At(double along)
    {
        if (along <= 0 || _points.Length == 1)
        {
            return _points[0];
        }

        for (var i = 1; i < _points.Length; i++)
        {
            if (along <= _along[i])
            {
                var length = _along[i] - _along[i - 1];
                var t = length > 0 ? (along - _along[i - 1]) / length : 1;
                var (a, b) = (_points[i - 1], _points[i]);
                return new GeoPoint(a.Latitude + (t * (b.Latitude - a.Latitude)), a.Longitude + (t * (b.Longitude - a.Longitude)));
            }
        }

        return _points[^1];
    }

    private static List<GeoPoint> Course(Route route)
    {
        ArgumentNullException.ThrowIfNull(route);
        var points = new List<GeoPoint>(route.Points);
        if (points.Count == 0 || !points[^1].Equals(route.Ziel))
        {
            points.Add(route.Ziel);
        }

        return points;
    }

    private static (double X, double Y) Local(GeoPoint origin, GeoPoint p, double cosLat) =>
        ((p.Longitude - origin.Longitude) * MetresPerDegree * cosLat, (p.Latitude - origin.Latitude) * MetresPerDegree);
}
