namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// One file or folder of a share. <paramref name="Path"/> is relative to the share root,
/// <c>/</c>-separated, unescaped, without a leading or trailing <c>/</c>, and empty for the listed
/// folder itself.
/// </summary>
public sealed record ShareEntry(string Path, string Name, bool IsFolder, long Size, DateTimeOffset Modified, string ETag);
