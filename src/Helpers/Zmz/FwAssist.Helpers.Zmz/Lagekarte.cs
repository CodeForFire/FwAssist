namespace FwAssist.Helpers.Zmz;

/// <summary>One Taschenkarte of the handbook: a kind of Einsatz with the Streitkräfte.</summary>
/// <param name="Lage">Which one, as stored.</param>
/// <param name="Title">Its name on the button and over the card.</param>
/// <param name="Sections">Allgemeines, Erkundung, Zuständig, Führung, Maßnahmen, Besonderheiten.</param>
public sealed record Lagekarte(ZmzLage Lage, string Title, IReadOnlyList<Section> Sections);
