using FwAssist.Core.Map;

namespace FwAssist.AppLogic.Services.Map.Routing;

/// <summary>
/// A route over the road graph. It starts at the point asked for and runs, over the way nearest
/// to it, along the network to the point of the network nearest the destination; the last stretch,
/// <see cref="RestMetres"/>, is the straight line from there to <see cref="Ziel"/>. On foot that is
/// a few metres to a hydrant set back from the path; by vehicle it is where the crew gets out.
/// </summary>
/// <param name="Points">The course, from the start to the end of the network part.</param>
/// <param name="Metres">The length of <paramref name="Points"/>, the stretch to the first way included.</param>
/// <param name="RestMetres">The straight line from the last point to <paramref name="Ziel"/>.</param>
/// <param name="Ziel">Where the route was asked to go.</param>
/// <param name="Steps">What to do where, from the start to the end, the start and the end included.</param>
/// <param name="Restrictions">
/// Every restriction on a way the route uses, such as <c>private</c>, once each, in order. The fire
/// service may usually use such ways in an emergency, but should know.
/// </param>
public sealed record Route(
    IReadOnlyList<GeoPoint> Points,
    double Metres,
    double RestMetres,
    GeoPoint Ziel,
    IReadOnlyList<RouteStep> Steps,
    IReadOnlyList<string> Restrictions)
{
    /// <summary>The whole way to <see cref="Ziel"/>, the last straight stretch included.</summary>
    public double TotalMetres => Metres + RestMetres;
}

/// <summary>One thing to do on a route.</summary>
/// <param name="AtMetres">How far along the route it comes, from the start.</param>
/// <param name="Kind">The turn, or the start or the end.</param>
/// <param name="Street">The street the route follows from here; null when it has no name.</param>
public sealed record RouteStep(double AtMetres, Abbiegung Kind, string? Street);

/// <summary>How a route turns where two ways meet.</summary>
public enum Abbiegung
{
    Start,
    Geradeaus,
    LeichtRechts,
    Rechts,
    ScharfRechts,
    LeichtLinks,
    Links,
    ScharfLinks,
    Wenden,
    Ziel,
}
