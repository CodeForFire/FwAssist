using FwAssist.Core;

namespace FwAssist.Helpers.Stoppuhr;

/// <summary>A time by which something is due, and what the screen says when it is reached.</summary>
/// <param name="At">When it is due, from the start of the run.</param>
/// <param name="Text">What is due then.</param>
/// <param name="InSekunden">
/// Whether the time reads in seconds: the Zeitnehmer of a Leistungsprüfung calls out „60 Sekunden“,
/// not „eine Minute“ (#174). An own mark reads as it was typed, in minutes and seconds.
/// </param>
public sealed record Zeitmarke(TimeSpan At, string Text, bool InSekunden = false)
{
    /// <summary>The time as the screen shows it: "60 s", or "01:00".</summary>
    public string Zeit => InSekunden ? $"{Formatting.UngroupedNumber((int)At.TotalSeconds)} s" : Formatting.Duration(At);
}
