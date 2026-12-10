namespace FwAssist.AppLogic.Services.Documents;

/// <summary>The outcome of a sync. <paramref name="Skipped"/> lists the paths of files over the size cap.</summary>
public sealed record SyncReport(int Downloaded, int Removed, IReadOnlyList<string> Skipped);
