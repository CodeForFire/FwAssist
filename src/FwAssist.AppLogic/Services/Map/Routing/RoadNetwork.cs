namespace FwAssist.AppLogic.Services.Map.Routing;

/// <summary>
/// The part of a road graph a route is computed in: the edges of one window, with the nodes they
/// meet at. Built once per window and read by <see cref="Router"/> only.
/// </summary>
public sealed class RoadNetwork
{
    private readonly Dictionary<long, int> _nodes = new();

    /// <param name="edges">The edges; one without a course of two points or a positive length is left out.</param>
    /// <param name="driveBlockedNodes">The nodes a vehicle may not pass through, such as a bollard; a route may still end at one.</param>
    public RoadNetwork(IEnumerable<RoadEdge> edges, IEnumerable<long>? driveBlockedNodes = null)
    {
        ArgumentNullException.ThrowIfNull(edges);
        var kept = new List<RoadEdge>();
        var outgoing = new List<List<(int Edge, bool Forward)>>();
        foreach (var edge in edges)
        {
            if (edge.Points.Count < 2 || !double.IsFinite(edge.Metres) || edge.Metres <= 0)
            {
                continue;
            }

            var from = Node(edge.From, outgoing);
            var to = Node(edge.To, outgoing);
            outgoing[from].Add((kept.Count, true));
            outgoing[to].Add((kept.Count, false));
            kept.Add(edge);
        }

        Edges = kept;
        Outgoing = outgoing;
        Blocked = new bool[outgoing.Count];
        foreach (var index in (driveBlockedNodes ?? []).Where(_nodes.ContainsKey).Select(n => _nodes[n]))
        {
            Blocked[index] = true;
        }
    }

    /// <summary>No edge at all: the window holds no way the graph knows.</summary>
    public bool IsEmpty => Edges.Count == 0;

    internal IReadOnlyList<RoadEdge> Edges { get; }

    /// <summary>For each node, the edges leaving it, and whether each is travelled forward from there.</summary>
    internal IReadOnlyList<List<(int Edge, bool Forward)>> Outgoing { get; }

    /// <summary>For each node, whether a vehicle may not pass through it.</summary>
    internal bool[] Blocked { get; }

    internal int NodeOf(long id) => _nodes[id];

    private int Node(long id, List<List<(int Edge, bool Forward)>> outgoing)
    {
        if (!_nodes.TryGetValue(id, out var index))
        {
            index = outgoing.Count;
            _nodes[id] = index;
            outgoing.Add([]);
        }

        return index;
    }
}
