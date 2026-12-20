namespace FwAssist.Helpers.Erstmassnahmen;

/// <summary>A heading with its lines, notes under them, and the source shown on screen.</summary>
public sealed record Abschnitt(string Titel, IReadOnlyList<Zeile> Zeilen, IReadOnlyList<string> Hinweise, string Quelle)
{
    public bool HasHinweise => Hinweise.Count > 0;
}
