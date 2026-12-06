using System.Globalization;

namespace FwAssist.Helpers.Stoppuhr;

/// <summary>
/// A stopwatch as a value: the time banked by earlier runs, plus the instant the current run began.
/// Instants are read off a monotonic clock (<see cref="TimeProvider.GetTimestamp"/>), never the
/// wall clock, so changing the phone's time neither adds nor removes any. Elapsed time is always
/// computed from that clock, never counted up by ticks, so a phone that sleeps through a minute
/// still shows the right time when it wakes.
/// </summary>
public sealed record StopwatchState(TimeSpan Banked, TimeSpan? RunningSince)
{
    /// <summary>
    /// How far the monotonic clock and the wall clock may disagree about a run before the monotonic
    /// instant no longer counts as one of this boot. The wall clock is corrected by a second or two
    /// now and then; a restart moves the monotonic clock by hours.
    /// </summary>
    public static readonly TimeSpan SameBootWithin = TimeSpan.FromSeconds(5);

    /// <summary>
    /// No stored time is longer than this. A value past it is damage, not a run, and reading it
    /// back must not overflow the arithmetic below.
    /// </summary>
    public static readonly TimeSpan Longest = TimeSpan.FromDays(36500);

    public static StopwatchState Zero { get; } = new(TimeSpan.Zero, null);

    public bool IsRunning => RunningSince is not null;

    /// <summary>
    /// What <see cref="Persisted"/> wrote, read back at the monotonic instant <paramref name="now"/>
    /// and the wall clock's <paramref name="wallNow"/>. A run of this boot comes back exactly. The
    /// monotonic clock starts over when the phone restarts, so a run from before a restart is
    /// worked out from the wall clock instead and <paramref name="estimated"/> says so: it is off by
    /// whatever the phone's time was changed by. Nothing, or a damaged value, is <see cref="Zero"/>.
    /// </summary>
    public static StopwatchState Rehydrate(string? stored, TimeSpan now, DateTimeOffset wallNow, out bool estimated)
    {
        estimated = false;
        var parts = (stored ?? string.Empty).Split(';');
        if (!TryTicks(parts[0], out var banked) || banked < 0 || banked > Longest.Ticks)
        {
            return Zero;
        }

        var stopped = new StopwatchState(TimeSpan.FromTicks(banked), null);
        if (parts.Length == 1)
        {
            return stopped;
        }

        // A monotonic instant is never negative; one that is would overflow the subtraction below.
        if (parts.Length != 3 || !TryTicks(parts[1], out var since) || since < 0 || !TryTicks(parts[2], out var started)
            || started < DateTimeOffset.MinValue.UtcTicks || started > DateTimeOffset.MaxValue.UtcTicks)
        {
            return Zero;
        }

        var byMonotonic = now - TimeSpan.FromTicks(since);
        var byWall = wallNow - new DateTimeOffset(started, TimeSpan.Zero);
        if (byMonotonic >= TimeSpan.Zero && (byMonotonic - byWall).Duration() <= SameBootWithin)
        {
            return stopped with { RunningSince = TimeSpan.FromTicks(since) };
        }

        // Restarted since, or the phone's time was changed: the monotonic instant means nothing
        // now. A wall clock that reads earlier than the start cannot say how long it ran either,
        // so the run comes back stopped at what was banked.
        estimated = true;
        return byWall >= TimeSpan.Zero ? new StopwatchState(stopped.Banked + byWall, now) : stopped;
    }

    /// <summary>Elapsed time at the monotonic instant <paramref name="now"/>.</summary>
    public TimeSpan ElapsedAt(TimeSpan now) => RunningSince is { } since ? Banked + (now - since) : Banked;

    public StopwatchState Start(TimeSpan now) => IsRunning ? this : this with { RunningSince = now };

    public StopwatchState Stop(TimeSpan now) => IsRunning ? new StopwatchState(ElapsedAt(now), null) : this;

    /// <summary>
    /// The state as <see cref="Rehydrate"/> reads it back, in invariant culture: the banked ticks,
    /// and for a run the monotonic instant it began at and the wall-clock time that was then.
    /// </summary>
    public string Persisted(TimeSpan now, DateTimeOffset wallNow)
    {
        if (RunningSince is not { } since)
        {
            return Banked.Ticks.ToString(CultureInfo.InvariantCulture);
        }

        var started = wallNow - (now - since);
        return string.Create(CultureInfo.InvariantCulture, $"{Banked.Ticks};{since.Ticks};{started.UtcTicks}");
    }

    private static bool TryTicks(string text, out long ticks) =>
        long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out ticks);
}
