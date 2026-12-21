namespace FwAssist.Helpers.Motorsaege;

/// <summary>A heading with its lines, an optional drawing, notes, and the source shown on screen.</summary>
public sealed record Abschnitt(string Titel, IReadOnlyList<Zeile> Zeilen, IReadOnlyList<string> Hinweise, string Quelle, Zeichnung? Zeichnung = null)
{
    public bool HasHinweise => Hinweise.Count > 0;

    public bool HasZeichnung => Zeichnung is not null;
}
