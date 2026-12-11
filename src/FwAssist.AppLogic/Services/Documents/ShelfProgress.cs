namespace FwAssist.AppLogic.Services.Documents;

/// <summary>How many of the files that need downloading are done, and for which Wehr (its shown name, see <see cref="ShelfNames"/>; its server while it is added).</summary>
public sealed record ShelfProgress(string Name, int Done, int Total);
