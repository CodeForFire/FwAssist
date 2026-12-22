using FwAssist.AppLogic.Services.Map.Routing;

namespace FwAssist.Helpers.Hydranten;

/// <summary>
/// What a search for the way on foot found: the route, or none. With none, <paramref name="Hinweis"/>
/// says why when no search will do better, such as a missing road graph; null means only that no
/// way was found from here, and moving on may find one.
/// </summary>
public sealed record Wegsuche(Route? Route, string? Hinweis = null);
