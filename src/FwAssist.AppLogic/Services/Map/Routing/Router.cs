using FwAssist.Core.Map;

namespace FwAssist.AppLogic.Services.Map.Routing;

/// <summary>
/// Shortest routes over a <see cref="RoadNetwork"/>, by length. A point is first put on the
/// nearest way its <see cref="Fortbewegung"/> may use: neither the start nor a hydrant lies
/// exactly on one. A vehicle keeps to one-way streets and does not pass a bollard or the like, but
/// may end at one; its route ends where the drivable network comes closest to the destination, and
/// the rest is on foot (#60).
/// </summary>
public static class Router
{
    /// <summary>A start, or a destination on foot, further than this from every usable way has no route.</summary>
    public const double MaxSnapMetres = 150;

    /// <summary>A bend smaller than this along the same street is no turn worth saying.</summary>
    public const double SameStreetTurnDegrees = 60;

    // A point this close to the end of an edge stands on its node.
    private const double AtNodeMetres = 0.5;

    // Below this a turn is straight on.
    private const double StraightDegrees = 20;

    // Two points of a course closer than this are one: where two ways meet, the end of one,
    // interpolated, and the start of the next differ only by rounding.
    private const double SamePointMetres = 0.01;

    // Metres per degree of latitude on GeoMath's sphere, so a distance here is one by GeoMath too;
    // with the cosine of the latitude for longitude.
    private const double MetresPerDegree = GeoMath.EarthRadiusMetres * Math.PI / 180;

    /// <summary>The shortest route from <paramref name="from"/> to <paramref name="to"/>, or null when there is none.</summary>
    public static Route? Find(RoadNetwork network, GeoPoint from, GeoPoint to, Fortbewegung mode)
    {
        ArgumentNullException.ThrowIfNull(to);
        return FindMany(network, from, [to], mode, double.PositiveInfinity)[0];
    }

    /// <summary>
    /// The shortest route from <paramref name="from"/> to each of <paramref name="targets"/>, in their
    /// order, from one search. A target without a route, or whose route on the network would be longer
    /// than <paramref name="maxMetres"/>, gets null.
    /// </summary>
    public static IReadOnlyList<Route?> FindMany(RoadNetwork network, GeoPoint from, IReadOnlyList<GeoPoint> targets, Fortbewegung mode, double maxMetres)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(targets);
        var routes = new Route?[targets.Count];
        if (Snap(network, from, mode, MaxSnapMetres) is not { } start)
        {
            return routes;
        }

        var ends = targets
            .Select(t => Snap(network, t, mode, mode == Fortbewegung.Fahrzeug ? double.PositiveInfinity : MaxSnapMetres))
            .ToList();
        var search = new Search(network, mode, start, maxMetres - start.Distance, ends);
        for (var i = 0; i < targets.Count; i++)
        {
            if (ends[i] is { } end && search.Legs(end) is { } legs)
            {
                routes[i] = Build(network, mode, from, start, end, targets[i], legs);
            }
        }

        return routes;
    }

    /// <summary>
    /// How far <paramref name="point"/> is from the nearest way <paramref name="mode"/> may use, in
    /// metres; null when none lies within <see cref="MaxSnapMetres"/>.
    /// </summary>
    public static double? MetresToWay(RoadNetwork network, GeoPoint point, Fortbewegung mode)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(point);
        return Snap(network, point, mode, MaxSnapMetres)?.Distance;
    }

    // The point of the usable way nearest to `point`, no further than `maxMetres`, as the edge and
    // the metres along it from its From node.
    private static Snapped? Snap(RoadNetwork network, GeoPoint point, Fortbewegung mode, double maxMetres)
    {
        var cosLat = Math.Cos(point.Latitude * Math.PI / 180);
        Snapped? best = null;
        for (var e = 0; e < network.Edges.Count; e++)
        {
            var edge = network.Edges[e];
            if (!edge.Allows(mode, forward: true) && !edge.Allows(mode, forward: false))
            {
                continue;
            }

            double along = 0;
            (double Distance, double Along, GeoPoint Point)? nearest = null;
            for (var i = 0; i + 1 < edge.Points.Count; i++)
            {
                var a = edge.Points[i];
                var b = edge.Points[i + 1];
                var (ax, ay) = Local(point, a, cosLat);
                var (bx, by) = Local(point, b, cosLat);
                var (sx, sy) = (bx - ax, by - ay);
                var length = Math.Sqrt((sx * sx) + (sy * sy));
                var t = length > 0 ? Math.Clamp(-((ax * sx) + (ay * sy)) / (length * length), 0, 1) : 0;
                var (cx, cy) = (ax + (t * sx), ay + (t * sy));
                var distance = Math.Sqrt((cx * cx) + (cy * cy));
                if (nearest is not { } n || distance < n.Distance)
                {
                    nearest = (distance, along + (t * length), new GeoPoint(a.Latitude + (t * (b.Latitude - a.Latitude)), a.Longitude + (t * (b.Longitude - a.Longitude))));
                }

                along += length;
            }

            if (nearest is { } found && found.Distance <= maxMetres && (best is not { } b2 || found.Distance < b2.Distance))
            {
                var offset = along > 0 ? found.Along / along * edge.Metres : 0;
                best = new Snapped(e, offset, found.Point, found.Distance);
            }
        }

        return best;
    }

    private static (double X, double Y) Local(GeoPoint origin, GeoPoint p, double cosLat) =>
        ((p.Longitude - origin.Longitude) * MetresPerDegree * cosLat, (p.Latitude - origin.Latitude) * MetresPerDegree);

    private static Route Build(RoadNetwork network, Fortbewegung mode, GeoPoint from, Snapped start, Snapped end, GeoPoint ziel, List<Leg> legs)
    {
        var points = new List<GeoPoint> { from };
        var steps = new List<RouteStep>();
        var restrictions = new List<string>();
        var metres = start.Distance;
        string? street = null;
        Leg? previous = null;
        foreach (var leg in legs)
        {
            var edge = network.Edges[leg.Edge];
            var slice = Slice(edge, leg.From, leg.To);
            for (var i = 0; i < slice.Count; i++)
            {
                if (GeoMath.Metres(slice[i], points[^1]) > SamePointMetres)
                {
                    points.Add(slice[i]);
                }
            }

            if (edge.Access(mode) is { } access && !restrictions.Contains(access, StringComparer.Ordinal))
            {
                restrictions.Add(access);
            }

            if (leg.Length > 0)
            {
                if (previous is not { } before)
                {
                    street = edge.Name;
                    steps.Add(new RouteStep(0, Abbiegung.Start, street));
                }
                else if (Turn(network, before, leg, street) is { } kind)
                {
                    street = edge.Name;
                    steps.Add(new RouteStep(metres, kind, street));
                }
                else if (edge.Name is not null)
                {
                    street = edge.Name;
                }

                previous = leg;
            }

            metres += leg.Length;
        }

        if (steps.Count == 0)
        {
            steps.Add(new RouteStep(0, Abbiegung.Start, null));
        }

        steps.Add(new RouteStep(metres, Abbiegung.Ziel, null));
        return new Route(points, metres, GeoMath.Metres(end.Point, ziel), ziel, steps, restrictions);
    }

    // The turn from one leg into the next, or null when it is none worth saying: a slight bend
    // along the same street, or straight on into a street without a name.
    private static Abbiegung? Turn(RoadNetwork network, Leg before, Leg after, string? street)
    {
        var inSlice = Slice(network.Edges[before.Edge], before.From, before.To);
        var outSlice = Slice(network.Edges[after.Edge], after.From, after.To);
        var inBearing = GeoMath.Bearing(inSlice[^2], inSlice[^1]);
        var outBearing = GeoMath.Bearing(outSlice[0], outSlice[1]);
        var angle = GeoMath.Normalize(outBearing - inBearing);
        if (angle > 180)
        {
            angle -= 360;
        }

        var name = network.Edges[after.Edge].Name;
        var sameStreet = name is null || string.Equals(name, street, StringComparison.Ordinal);
        if (sameStreet && Math.Abs(angle) < SameStreetTurnDegrees)
        {
            return null;
        }

        return Math.Abs(angle) switch
        {
            < StraightDegrees => Abbiegung.Geradeaus,
            < 60 => angle > 0 ? Abbiegung.LeichtRechts : Abbiegung.LeichtLinks,
            < 130 => angle > 0 ? Abbiegung.Rechts : Abbiegung.Links,
            < 170 => angle > 0 ? Abbiegung.ScharfRechts : Abbiegung.ScharfLinks,
            _ => Abbiegung.Wenden,
        };
    }

    // The course of an edge between two distances along it, in the order travelled: at least two
    // points, both ends interpolated.
    private static List<GeoPoint> Slice(RoadEdge edge, double from, double to)
    {
        var forward = to >= from;
        var (low, high) = forward ? (from, to) : (to, from);
        var lengths = new double[edge.Points.Count - 1];
        double total = 0;
        for (var i = 0; i < lengths.Length; i++)
        {
            lengths[i] = GeoMath.Metres(edge.Points[i], edge.Points[i + 1]);
            total += lengths[i];
        }

        var scale = total > 0 ? edge.Metres / total : 0;
        var points = new List<GeoPoint> { At(edge, lengths, scale, low) };
        double along = 0;
        for (var i = 0; i < lengths.Length - 1; i++)
        {
            along += lengths[i] * scale;
            if (along > low && along < high)
            {
                points.Add(edge.Points[i + 1]);
            }
        }

        points.Add(At(edge, lengths, scale, high));
        if (!forward)
        {
            points.Reverse();
        }

        return points;
    }

    private static GeoPoint At(RoadEdge edge, double[] lengths, double scale, double offset)
    {
        double along = 0;
        for (var i = 0; i < lengths.Length; i++)
        {
            var length = lengths[i] * scale;
            if (offset <= along + length || i == lengths.Length - 1)
            {
                var t = length > 0 ? Math.Clamp((offset - along) / length, 0, 1) : 0;
                var a = edge.Points[i];
                var b = edge.Points[i + 1];
                return new GeoPoint(a.Latitude + (t * (b.Latitude - a.Latitude)), a.Longitude + (t * (b.Longitude - a.Longitude)));
            }

            along += length;
        }

        return edge.Points[^1];
    }

    private readonly record struct Snapped(int Edge, double Offset, GeoPoint Point, double Distance);

    // A stretch of one edge travelled from one distance along it to another.
    private readonly record struct Leg(int Edge, double From, double To)
    {
        public double Length => Math.Abs(To - From);
    }

    // One Dijkstra from the start, over nodes, until every node a target's edge ends at is settled
    // or the limit is passed.
    private sealed class Search
    {
        private readonly RoadNetwork _network;
        private readonly Fortbewegung _mode;
        private readonly Snapped _start;
        private readonly double[] _distance;
        private readonly int[] _previousNode;
        private readonly (int Edge, bool Forward)[] _previousEdge;

        public Search(RoadNetwork network, Fortbewegung mode, Snapped start, double limit, IReadOnlyList<Snapped?> ends)
        {
            _network = network;
            _mode = mode;
            _start = start;
            var count = network.Outgoing.Count;
            _distance = Enumerable.Repeat(double.PositiveInfinity, count).ToArray();
            _previousNode = Enumerable.Repeat(-1, count).ToArray();
            _previousEdge = new (int, bool)[count];

            var wanted = new HashSet<int>();
            foreach (var edge in ends.OfType<Snapped>().Select(e => network.Edges[e.Edge]))
            {
                wanted.Add(network.NodeOf(edge.From));
                wanted.Add(network.NodeOf(edge.To));
            }

            var queue = new PriorityQueue<int, double>();
            var first = network.Edges[start.Edge];
            Reach(network.NodeOf(first.To), start.Edge, true, first.Metres - start.Offset, queue);
            Reach(network.NodeOf(first.From), start.Edge, false, start.Offset, queue);
            var settled = new bool[count];
            while (wanted.Count > 0 && queue.TryDequeue(out var node, out var distance))
            {
                if (settled[node] || distance > _distance[node])
                {
                    continue;
                }

                if (distance > limit)
                {
                    break;
                }

                settled[node] = true;
                wanted.Remove(node);

                // A vehicle may reach a bollard, but not pass it.
                if (mode == Fortbewegung.Fahrzeug && network.Blocked[node])
                {
                    continue;
                }

                foreach (var (e, forward) in network.Outgoing[node])
                {
                    var edge = network.Edges[e];
                    if (edge.Allows(mode, forward))
                    {
                        var next = network.NodeOf(forward ? edge.To : edge.From);
                        if (distance + edge.Metres < _distance[next])
                        {
                            _distance[next] = distance + edge.Metres;
                            _previousNode[next] = node;
                            _previousEdge[next] = (e, forward);
                            queue.Enqueue(next, _distance[next]);
                        }
                    }
                }
            }

            Limit = limit;
        }

        private double Limit { get; }

        // The legs of the shortest way from the start to `end`, or null when there is none within the limit.
        public List<Leg>? Legs(Snapped end)
        {
            var edge = _network.Edges[end.Edge];
            var from = _network.NodeOf(edge.From);
            var to = _network.NodeOf(edge.To);
            var best = double.PositiveInfinity;
            List<Leg>? legs = null;

            // Along the very edge the start is on.
            if (end.Edge == _start.Edge && edge.Allows(_mode, end.Offset >= _start.Offset))
            {
                best = Math.Abs(end.Offset - _start.Offset);
                legs = [new Leg(end.Edge, _start.Offset, end.Offset)];
            }

            // Into the edge at its From node, or back into it at its To node.
            if (edge.Allows(_mode, forward: true) && CanEnter(from, end.Offset) && _distance[from] + end.Offset < best)
            {
                best = _distance[from] + end.Offset;
                legs = [.. Path(from), new Leg(end.Edge, 0, end.Offset)];
            }

            if (edge.Allows(_mode, forward: false) && CanEnter(to, edge.Metres - end.Offset) && _distance[to] + edge.Metres - end.Offset < best)
            {
                best = _distance[to] + edge.Metres - end.Offset;
                legs = [.. Path(to), new Leg(end.Edge, edge.Metres, end.Offset)];
            }

            return best <= Limit ? legs : null;
        }

        // A vehicle that reached a blocked node may stop there, but not drive on into the edge.
        private bool CanEnter(int node, double metresIntoEdge) =>
            _mode != Fortbewegung.Fahrzeug || !_network.Blocked[node] || metresIntoEdge < AtNodeMetres;

        private List<Leg> Path(int node)
        {
            var legs = new List<Leg>();
            while (_previousNode[node] >= 0)
            {
                var (e, forward) = _previousEdge[node];
                var length = _network.Edges[e].Metres;
                legs.Add(forward ? new Leg(e, 0, length) : new Leg(e, length, 0));
                node = _previousNode[node];
            }

            // The node the start reached first, over the stretch of its own edge.
            var (startEdge, startForward) = _previousEdge[node];
            var startLength = _network.Edges[startEdge].Metres;
            legs.Add(new Leg(startEdge, _start.Offset, startForward ? startLength : 0));
            legs.Reverse();
            return legs;
        }

        private void Reach(int node, int edge, bool forward, double distance, PriorityQueue<int, double> queue)
        {
            if (_network.Edges[edge].Allows(_mode, forward) && distance < _distance[node])
            {
                _distance[node] = distance;
                _previousNode[node] = -1;
                _previousEdge[node] = (edge, forward);
                queue.Enqueue(node, distance);
            }
        }
    }
}
