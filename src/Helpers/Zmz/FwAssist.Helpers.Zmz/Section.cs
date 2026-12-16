namespace FwAssist.Helpers.Zmz;

/// <summary>A heading with its lines.</summary>
public sealed record Section(string Title, IReadOnlyList<Line> Lines);
