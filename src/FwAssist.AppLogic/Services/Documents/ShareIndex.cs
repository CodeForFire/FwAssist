using FwAssist.AppLogic.Services.Wehrdaten;

namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// What the phone holds of a share: the link's text, the Wehr's name (the shared folder's name, else the
/// server's host; display text only, never a path), when it was synced and the files.
/// <paramref name="Wehrdaten"/> lists the accepted files of <see cref="WehrdatenArt.Folder"/>, kept apart
/// from the documents so the browser, the counts and the sizes never see them;
/// <paramref name="WehrdatenFehler"/> what the last sync refused there. Both are null in an index written
/// before Wehrdaten existed.
/// </summary>
public sealed record ShareIndex(
    string Link,
    string Name,
    DateTimeOffset LastSync,
    IReadOnlyList<SharedDocument> Documents,
    IReadOnlyList<SharedDocument>? Wehrdaten = null,
    IReadOnlyList<WehrdatenFehler>? WehrdatenFehler = null);
