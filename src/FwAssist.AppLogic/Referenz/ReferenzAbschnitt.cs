namespace FwAssist.AppLogic.Referenz;

/// <summary>
/// One section of a helper's reference page: a heading, keyed lines, an optional drawing, notes, and
/// the source shown on screen, which may be empty. <c>FwAssist.Ui</c>'s <c>Referenzabschnitte</c> shows a list of them.
/// </summary>
public sealed record ReferenzAbschnitt(
    string Titel,
    IReadOnlyList<ReferenzZeile> Zeilen,
    IReadOnlyList<string> Hinweise,
    string Quelle,
    ReferenzZeichnung? Zeichnung = null)
{
    public bool HasHinweise => Hinweise.Count > 0;

    public bool HasQuelle => Quelle.Length > 0;

    public bool HasZeichnung => Zeichnung is not null;
}
