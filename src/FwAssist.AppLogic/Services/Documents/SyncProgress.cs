namespace FwAssist.AppLogic.Services.Documents;

/// <summary>How many of the files that need downloading are done.</summary>
public sealed record SyncProgress(int Done, int Total);
