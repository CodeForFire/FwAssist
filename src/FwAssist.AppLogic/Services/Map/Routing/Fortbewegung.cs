namespace FwAssist.AppLogic.Services.Map.Routing;

/// <summary>How a route is travelled, which decides the ways it may use (#60).</summary>
public enum Fortbewegung
{
    /// <summary>On foot, and so also where a hose is laid: every walkable way, footways and yards included.</summary>
    ZuFuss,

    /// <summary>By vehicle: drivable ways only, one-way streets and barriers kept to.</summary>
    Fahrzeug,
}
