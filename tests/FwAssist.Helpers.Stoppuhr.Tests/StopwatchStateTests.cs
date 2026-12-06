namespace FwAssist.Helpers.Stoppuhr.Tests;

public class StopwatchStateTests
{
    // An arbitrary monotonic instant: only differences between instants mean anything.
    private static readonly TimeSpan T0 = TimeSpan.FromHours(50);

    private static TimeSpan At(double seconds) => T0 + TimeSpan.FromSeconds(seconds);

    [Fact]
    public void A_fresh_stopwatch_shows_zero_and_is_not_running()
    {
        Assert.False(StopwatchState.Zero.IsRunning);
        Assert.Equal(TimeSpan.Zero, StopwatchState.Zero.ElapsedAt(T0));
    }

    [Fact]
    public void Running_time_comes_from_the_clock()
    {
        var s = StopwatchState.Zero.Start(T0);

        Assert.True(s.IsRunning);
        Assert.Equal(TimeSpan.FromSeconds(90), s.ElapsedAt(At(90)));
    }

    [Fact]
    public void Stopping_banks_the_time_and_a_new_run_adds_to_it()
    {
        var s = StopwatchState.Zero.Start(T0).Stop(At(30));

        Assert.False(s.IsRunning);
        Assert.Equal(TimeSpan.FromSeconds(30), s.ElapsedAt(At(3600)));

        s = s.Start(At(100));
        Assert.Equal(TimeSpan.FromSeconds(40), s.ElapsedAt(At(110)));
    }

    [Fact]
    public void Starting_twice_keeps_the_first_start()
    {
        var s = StopwatchState.Zero.Start(T0);

        Assert.Same(s, s.Start(At(10)));
    }

    [Fact]
    public void Stopping_a_stopped_stopwatch_changes_nothing() =>
        Assert.Same(StopwatchState.Zero, StopwatchState.Zero.Stop(T0));

    // Android kills a background app without warning; the run is written down and read back (#129).
    private static readonly DateTimeOffset Wall = new(2026, 11, 3, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_run_read_back_in_the_same_boot_is_exactly_the_run_that_was_written()
    {
        var running = new StopwatchState(TimeSpan.FromSeconds(12), At(0));
        var stored = running.Persisted(At(30), Wall.AddSeconds(30));

        var back = StopwatchState.Rehydrate(stored, At(95), Wall.AddSeconds(95), out var estimated);

        Assert.Equal(running, back);
        Assert.False(estimated);
        Assert.Equal(TimeSpan.FromSeconds(107), back.ElapsedAt(At(95)));
    }

    [Fact]
    public void A_stopped_time_is_read_back_stopped()
    {
        var stopped = new StopwatchState(TimeSpan.FromSeconds(42.5), null);
        var stored = stopped.Persisted(At(0), Wall);

        var back = StopwatchState.Rehydrate(stored, At(500), Wall.AddDays(3), out var estimated);

        Assert.Equal(stopped, back);
        Assert.False(estimated);
        Assert.DoesNotContain(';', stored);
    }

    [Fact]
    public void What_is_written_does_not_depend_on_the_culture()
    {
        var running = new StopwatchState(TimeSpan.FromTicks(1_234_567), TimeSpan.FromTicks(89_000_000));

        Assert.Equal($"1234567;89000000;{Wall.UtcTicks}", running.Persisted(TimeSpan.FromTicks(89_000_000), Wall));
        Assert.Equal("0", StopwatchState.Zero.Persisted(At(0), Wall));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("1,5")]
    [InlineData("10;20")]
    [InlineData("10;x;30")]
    [InlineData("10;20;x")]
    [InlineData("10;20;-1")]
    [InlineData("10;20;9223372036854775807")]
    [InlineData("10;20;30;40")]
    [InlineData("10;-1;30")]
    [InlineData("10;-9223372036854775808;30")]
    [InlineData("9223372036854775807")]
    [InlineData("9223372036854775807;20;30")]
    public void Nothing_or_a_damaged_value_is_a_fresh_stopwatch(string? stored)
    {
        var back = StopwatchState.Rehydrate(stored, At(0), Wall, out var estimated);

        Assert.Equal(StopwatchState.Zero, back);
        Assert.False(estimated);
    }

    // After a restart the monotonic clock starts over: its old instant lies in the future.
    [Fact]
    public void A_run_from_before_a_restart_is_worked_out_from_the_wall_clock_and_says_so()
    {
        var stored = new StopwatchState(TimeSpan.FromSeconds(10), At(0)).Persisted(At(0), Wall);
        var afterRestart = TimeSpan.FromSeconds(20);

        var back = StopwatchState.Rehydrate(stored, afterRestart, Wall.AddMinutes(5), out var estimated);

        Assert.True(estimated);
        Assert.True(back.IsRunning);
        Assert.Equal(afterRestart, back.RunningSince);
        Assert.Equal(TimeSpan.FromSeconds(310), back.ElapsedAt(afterRestart));
        Assert.Equal(TimeSpan.FromSeconds(315), back.ElapsedAt(afterRestart + TimeSpan.FromSeconds(5)));
    }

    // A restart long ago: the new uptime is past the old instant, but the two clocks disagree.
    [Fact]
    public void A_monotonic_clock_that_disagrees_with_the_wall_clock_is_not_believed()
    {
        var stored = StopwatchState.Zero.Start(At(0)).Persisted(At(0), Wall);

        var back = StopwatchState.Rehydrate(stored, At(3600), Wall.AddMinutes(2), out var estimated);

        Assert.True(estimated);
        Assert.Equal(TimeSpan.FromMinutes(2), back.ElapsedAt(At(3600)));
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(-5, false)]
    [InlineData(5.5, true)]
    [InlineData(-5.5, true)]
    public void A_wall_clock_corrected_by_a_few_seconds_is_still_the_same_boot(double correction, bool expected)
    {
        var stored = StopwatchState.Zero.Start(At(0)).Persisted(At(0), Wall);

        var back = StopwatchState.Rehydrate(stored, At(60), Wall.AddSeconds(60 + correction), out var estimated);

        Assert.Equal(expected, estimated);
        Assert.Equal(TimeSpan.FromSeconds(expected ? 60 + correction : 60), back.ElapsedAt(At(60)));
    }

    [Fact]
    public void A_wall_clock_that_reads_earlier_than_the_start_leaves_only_what_was_banked()
    {
        var stored = new StopwatchState(TimeSpan.FromSeconds(10), At(0)).Persisted(At(0), Wall);

        var back = StopwatchState.Rehydrate(stored, TimeSpan.FromSeconds(20), Wall.AddHours(-1), out var estimated);

        Assert.True(estimated);
        Assert.False(back.IsRunning);
        Assert.Equal(TimeSpan.FromSeconds(10), back.ElapsedAt(TimeSpan.FromSeconds(20)));
    }

    [Fact]
    public void A_run_read_back_at_the_very_instant_it_started_is_running_at_what_was_banked()
    {
        var stored = new StopwatchState(TimeSpan.FromSeconds(10), At(0)).Persisted(At(0), Wall);

        var back = StopwatchState.Rehydrate(stored, At(0), Wall, out var estimated);

        Assert.False(estimated);
        Assert.True(back.IsRunning);
        Assert.Equal(TimeSpan.FromSeconds(10), back.ElapsedAt(At(0)));
    }

    [Fact]
    public void The_longest_time_that_is_kept_still_reads_back()
    {
        var back = StopwatchState.Rehydrate(StopwatchState.Longest.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture), At(0), Wall, out _);

        Assert.Equal(StopwatchState.Longest, back.Banked);
        Assert.Equal(StopwatchState.Zero, StopwatchState.Rehydrate((StopwatchState.Longest.Ticks + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), At(0), Wall, out _));
    }

    [Fact]
    public void A_run_that_began_at_the_monotonic_clock_s_zero_reads_back()
    {
        var stored = StopwatchState.Zero.Start(TimeSpan.Zero).Persisted(TimeSpan.Zero, Wall);

        var back = StopwatchState.Rehydrate(stored, TimeSpan.FromSeconds(9), Wall.AddSeconds(9), out var estimated);

        Assert.False(estimated);
        Assert.Equal(TimeSpan.FromSeconds(9), back.ElapsedAt(TimeSpan.FromSeconds(9)));
    }
}
