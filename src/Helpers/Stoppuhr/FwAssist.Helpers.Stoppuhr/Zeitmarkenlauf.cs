namespace FwAssist.Helpers.Stoppuhr;

/// <summary>
/// Which of a <see cref="Zeitvorgabe"/>'s marks a run has passed. It is told the elapsed time, read
/// off the clock, and never counts ticks: a phone that slept through two marks reports both as one
/// event when it wakes, and each mark only once.
/// </summary>
public sealed class Zeitmarkenlauf
{
    private readonly Zeitvorgabe _vorgabe;
    private int _next;

    /// <summary>
    /// Starts following <paramref name="vorgabe"/> at <paramref name="elapsed"/>. What lies at or
    /// before that time counts as passed already and raises no event: a Vorgabe chosen at 2:30 does
    /// not ring for 1:00 and 2:00.
    /// </summary>
    public Zeitmarkenlauf(Zeitvorgabe vorgabe, TimeSpan elapsed)
    {
        ArgumentNullException.ThrowIfNull(vorgabe);
        _vorgabe = vorgabe;
        _ = Advance(elapsed);
    }

    /// <summary>The last mark passed, or <see langword="null"/> before the first.</summary>
    public Zeitmarke? Erreicht { get; private set; }

    /// <summary>Whether the run is past the Höchstzeit.</summary>
    public bool IsUeberschritten { get; private set; }

    /// <summary>
    /// Moves on to <paramref name="elapsed"/>. True when a mark was reached or the Höchstzeit passed
    /// since the last call: the moment to signal.
    /// </summary>
    public bool Advance(TimeSpan elapsed)
    {
        var happened = false;
        var marken = _vorgabe.Marken;
        while (_next < marken.Count && marken[_next].At <= elapsed)
        {
            Erreicht = marken[_next];
            _next++;
            happened = true;
        }

        if (!IsUeberschritten && elapsed > _vorgabe.Hoechstzeit)
        {
            IsUeberschritten = true;
            happened = true;
        }

        return happened;
    }
}
