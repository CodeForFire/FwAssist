using FwAssist.Core.Map;

namespace FwAssist.AppLogic.Services.Map.Routing;

/// <summary>
/// One piece of a way between two nodes of the road graph, drawn from <see cref="From"/> to
/// <see cref="To"/> (lagebuch-geodata FORMAT.md, "roads.gpkg").
/// </summary>
/// <param name="Id">The edge's <c>fid</c>.</param>
/// <param name="From">The <c>fid</c> of the node it starts at.</param>
/// <param name="To">The <c>fid</c> of the node it ends at.</param>
/// <param name="Metres">Its length along <paramref name="Points"/>.</param>
/// <param name="Points">Its course, at least two points, from <paramref name="From"/> to <paramref name="To"/>.</param>
/// <param name="WalkForward">Walkable from <paramref name="From"/> to <paramref name="To"/>.</param>
/// <param name="WalkBackward">Walkable from <paramref name="To"/> to <paramref name="From"/>.</param>
/// <param name="DriveForward">Drivable from <paramref name="From"/> to <paramref name="To"/>.</param>
/// <param name="DriveBackward">Drivable from <paramref name="To"/> to <paramref name="From"/>.</param>
/// <param name="Name">The street's name; null when OSM has none.</param>
/// <param name="FootAccess">A restriction on foot such as <c>private</c>; null when public.</param>
/// <param name="VehicleAccess">A restriction for vehicles; null when public.</param>
public sealed record RoadEdge(
    long Id,
    long From,
    long To,
    double Metres,
    IReadOnlyList<GeoPoint> Points,
    bool WalkForward,
    bool WalkBackward,
    bool DriveForward,
    bool DriveBackward,
    string? Name = null,
    string? FootAccess = null,
    string? VehicleAccess = null)
{
    /// <summary>Whether <paramref name="mode"/> may travel the edge from From to To (forward) or back.</summary>
    public bool Allows(Fortbewegung mode, bool forward) => mode switch
    {
        Fortbewegung.ZuFuss => forward ? WalkForward : WalkBackward,
        _ => forward ? DriveForward : DriveBackward,
    };

    /// <summary>The restriction that applies to <paramref name="mode"/>, or null when the edge is public for it.</summary>
    public string? Access(Fortbewegung mode) => mode == Fortbewegung.ZuFuss ? FootAccess : VehicleAccess;
}
