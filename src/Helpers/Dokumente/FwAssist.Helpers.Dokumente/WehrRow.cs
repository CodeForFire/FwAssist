namespace FwAssist.Helpers.Dokumente;

/// <summary>A Wehr as listed at the top of DOKUMENTE when there are several: its name and "12 Dateien".</summary>
public sealed record WehrRow(string Id, string Name, string FileCountText)
{
    /// <summary>What a screen reader says for the row: both lines as one stop.</summary>
    public string AccessibleName => $"{Name}. {FileCountText}";
}
