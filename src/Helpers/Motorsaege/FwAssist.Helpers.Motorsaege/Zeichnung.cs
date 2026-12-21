namespace FwAssist.Helpers.Motorsaege;

/// <summary>A drawing of a section.</summary>
/// <param name="Key">The key of its template in the view's <c>Motorsaegezeichnungen.axaml</c>.</param>
/// <param name="Name">What it shows, read out by a screen reader.</param>
public sealed record Zeichnung(string Key, string Name);
