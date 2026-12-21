namespace FwAssist.Helpers.Elektro;

/// <summary>A drawing of a section.</summary>
/// <param name="Key">The key of its template in the view's <c>Elektrozeichnungen.axaml</c>.</param>
/// <param name="Name">What it shows, read out by a screen reader.</param>
public sealed record Zeichnung(string Key, string Name);
