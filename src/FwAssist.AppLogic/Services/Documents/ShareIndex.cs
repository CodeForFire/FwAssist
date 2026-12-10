namespace FwAssist.AppLogic.Services.Documents;

/// <summary>What the phone holds of a share: the link's text, when it was synced and the files.</summary>
public sealed record ShareIndex(string Link, DateTimeOffset LastSync, IReadOnlyList<SharedDocument> Documents);
