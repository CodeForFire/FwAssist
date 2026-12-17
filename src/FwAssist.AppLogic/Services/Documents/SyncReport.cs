namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// The outcome of a sync. <paramref name="Removed"/> counts documents no longer in the share.
/// <paramref name="Skipped"/> lists the paths of files over the size cap or not received whole;
/// the phone keeps the version it had of them, if any. <paramref name="Ignored"/> counts the files
/// left out because they are no PDF, image or video (<see cref="DocumentTypes"/>).
/// </summary>
public sealed record SyncReport(int Downloaded, int Removed, IReadOnlyList<string> Skipped, int Ignored = 0);
