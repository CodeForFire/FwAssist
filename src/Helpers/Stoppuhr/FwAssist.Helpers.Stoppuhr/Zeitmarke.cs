namespace FwAssist.Helpers.Stoppuhr;

/// <summary>A time by which something is due, and what the screen says when it is reached.</summary>
public sealed record Zeitmarke(TimeSpan At, string Text);
