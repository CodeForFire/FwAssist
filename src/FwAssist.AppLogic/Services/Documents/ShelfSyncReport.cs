namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// The outcome of updating every Wehr. The counts add up over the Wehren that were updated;
/// a Wehr in <paramref name="Failed"/> keeps the copy it had. <paramref name="Ignored"/> counts the
/// files left out because they are no PDF, image or video.
/// </summary>
public sealed record ShelfSyncReport(int Downloaded, int Removed, IReadOnlyList<string> Skipped, IReadOnlyList<ShelfFailure> Failed, int Ignored = 0);
