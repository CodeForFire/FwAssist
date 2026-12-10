namespace FwAssist.Helpers.Dokumente;

/// <summary>A folder of the share as listed: its path from the share root, its name and "7 Dateien".</summary>
public sealed record FolderRow(string Path, string Name, string Detail);
