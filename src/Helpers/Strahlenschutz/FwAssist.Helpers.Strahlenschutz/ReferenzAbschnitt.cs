namespace FwAssist.Helpers.Strahlenschutz;

/// <summary>One reference section on a Strahlenschutz tab: a heading, keyed rows, plain lines, and its source.</summary>
public sealed record ReferenzAbschnitt(
    string Titel,
    IReadOnlyList<ReferenzZeile> Zeilen,
    IReadOnlyList<string> Hinweise,
    string Quelle)
{
    public bool HasHinweise => Hinweise.Count > 0;
}
