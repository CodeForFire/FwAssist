namespace FwAssist.Helpers.Dokumente;

/// <summary>A folder of the share as listed: its path from the share root, its name and "7 Dateien".</summary>
public sealed record FolderRow(string Path, string Name, string Detail)
{
    /// <summary>What a screen reader says for the row: both lines as one stop.</summary>
    public string AccessibleName => $"{Name}. {Detail}";
}
