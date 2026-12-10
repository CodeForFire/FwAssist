namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// What the phone holds of a share: the link's text, the Wehr's name (the shared folder's name, else the
/// server's host; display text only, never a path), when it was synced and the files.
/// </summary>
public sealed record ShareIndex(string Link, string Name, DateTimeOffset LastSync, IReadOnlyList<SharedDocument> Documents);
