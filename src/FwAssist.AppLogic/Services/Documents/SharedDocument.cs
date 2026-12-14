namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// One file of the share as it is kept on the phone. <paramref name="Path"/> is the remote path
/// relative to the share root, <paramref name="LocalFile"/> the name under the library folder
/// (a hash of the path, so nothing the server says ever becomes a path), and
/// <paramref name="Modified"/> is <see cref="DateTimeOffset.MinValue"/> when the server gave no date.
/// </summary>
public sealed record SharedDocument(string Path, string Name, long Size, DateTimeOffset Modified, string ETag, string LocalFile);
