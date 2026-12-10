namespace FwAssist.AppLogic.Services.Documents;

/// <summary>How many of the files that need downloading are done, and for which Wehr (its name, else its server).</summary>
public sealed record ShelfProgress(string Name, int Done, int Total);
