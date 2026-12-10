namespace FwAssist.Testing;

/// <summary>
/// A clock that moves only when a test moves it. The wall clock and the monotonic timestamp move
/// together under <see cref="Advance"/>; <see cref="SetWallClock"/> moves the wall clock alone, the
/// way a user changing the phone's time does. Timers made through it, such as a
/// <c>CancellationTokenSource</c> with a timeout, fire inside <see cref="Advance"/> and never on their own.
/// </summary>
internal sealed class FakeTimeProvider : TimeProvider
{
    private readonly Lock _gate = new();
    private readonly List<FakeTimer> _timers = [];
    private DateTimeOffset _now;
    private long _timestamp;

    public FakeTimeProvider(DateTimeOffset? start = null) =>
        _now = start ?? new DateTimeOffset(2026, 11, 3, 14, 0, 0, TimeSpan.Zero);

    // A fixed zone, so what a test or a screenshot shows does not depend on the machine.
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override DateTimeOffset GetUtcNow() => _now;

    public override long GetTimestamp()
    {
        lock (_gate)
        {
            return _timestamp;
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new FakeTimer(this, callback, state);
        lock (_gate)
        {
            _timers.Add(timer);
        }

        timer.Change(dueTime, period);
        return timer;
    }

    public void Advance(TimeSpan by)
    {
        long target;
        lock (_gate)
        {
            _now += by;
            target = _timestamp + by.Ticks;
        }

        // Fires every timer due on the way, in order, with the clock standing at its due time.
        while (true)
        {
            FakeTimer? next = null;
            lock (_gate)
            {
                long due = 0;
                foreach (var timer in _timers)
                {
                    if (timer.Due is { } d && d <= target && (next is null || d < due))
                    {
                        next = timer;
                        due = d;
                    }
                }

                if (next is null)
                {
                    _timestamp = target;
                    return;
                }

                _timestamp = Math.Max(_timestamp, due);
                next.Due = next.Period > TimeSpan.Zero ? _timestamp + next.Period.Ticks : null;
            }

            next.Fire();
        }
    }

    public void SetWallClock(DateTimeOffset now) => _now = now;

    private sealed class FakeTimer(FakeTimeProvider owner, TimerCallback callback, object? state) : ITimer
    {
        // The timestamp it fires at; null while stopped.
        public long? Due { get; set; }

        public TimeSpan Period { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (owner._gate)
            {
                Due = dueTime == Timeout.InfiniteTimeSpan ? null : owner._timestamp + dueTime.Ticks;
                Period = period == Timeout.InfiniteTimeSpan ? TimeSpan.Zero : period;
            }

            return true;
        }

        public void Fire() => callback(state);

        public void Dispose()
        {
            lock (owner._gate)
            {
                Due = null;
                owner._timers.Remove(this);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
