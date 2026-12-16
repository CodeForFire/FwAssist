namespace FwAssist.Helpers.Zmz;

/// <summary>
/// The Taschenkarten of Phase I that have content. The names are stored, so a value is never
/// renamed; a new one is appended.
/// </summary>
public enum ZmzLage
{
    UngeschuetztesFahrzeug,
    GeschuetztesFahrzeug,
    Kolonne,
    Munitionstransport,
    Kampfflugzeug,
    Truppenuebungsplatz,
    Kaserne,
    Flugfeld,
}
