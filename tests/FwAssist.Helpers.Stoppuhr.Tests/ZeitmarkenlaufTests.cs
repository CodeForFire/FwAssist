namespace FwAssist.Helpers.Stoppuhr.Tests;

public class ZeitmarkenlaufTests
{
    private static readonly Zeitvorgabe Vorgabe = EigeneZeiten.Vorgabe(
        TimeSpan.FromSeconds(190),
        [new(TimeSpan.FromSeconds(60), "Eins"), new(TimeSpan.FromSeconds(90), "Wasser"), new(TimeSpan.FromSeconds(120), "Zwei")]);

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void Nothing_happens_before_the_first_mark()
    {
        var lauf = new Zeitmarkenlauf(Vorgabe, TimeSpan.Zero);

        Assert.False(lauf.Advance(S(59.9)));
        Assert.Null(lauf.Erreicht);
        Assert.False(lauf.IsUeberschritten);
    }

    [Fact]
    public void A_mark_is_reached_at_its_time_and_only_once()
    {
        var lauf = new Zeitmarkenlauf(Vorgabe, TimeSpan.Zero);

        Assert.True(lauf.Advance(S(60)));
        Assert.Equal("Eins", lauf.Erreicht?.Text);
        Assert.False(lauf.Advance(S(61)));
        Assert.False(lauf.Advance(S(89)));
        Assert.Equal("Eins", lauf.Erreicht?.Text);
    }

    [Fact]
    public void Marks_slept_through_are_one_event_and_the_last_is_shown()
    {
        var lauf = new Zeitmarkenlauf(Vorgabe, TimeSpan.Zero);

        Assert.True(lauf.Advance(S(125)));

        Assert.Equal("Zwei", lauf.Erreicht?.Text);
        Assert.False(lauf.Advance(S(126)));
    }

    [Fact]
    public void The_hoechstzeit_is_exceeded_only_after_it_and_signals_once()
    {
        var lauf = new Zeitmarkenlauf(Vorgabe, S(150));

        Assert.False(lauf.Advance(S(190)));
        Assert.False(lauf.IsUeberschritten);
        Assert.True(lauf.Advance(S(190.1)));
        Assert.True(lauf.IsUeberschritten);
        Assert.False(lauf.Advance(S(400)));
        Assert.True(lauf.IsUeberschritten);
    }

    [Fact]
    public void Following_from_mid_run_passes_what_lies_behind_in_silence()
    {
        var lauf = new Zeitmarkenlauf(Vorgabe, S(200));

        Assert.Equal("Zwei", lauf.Erreicht?.Text);
        Assert.True(lauf.IsUeberschritten);
        Assert.False(lauf.Advance(S(201)));
    }

    [Fact]
    public void Without_a_hoechstzeit_the_time_is_never_exceeded()
    {
        var lauf = new Zeitmarkenlauf(Zeitvorgabe.Ohne, TimeSpan.Zero);

        Assert.False(lauf.Advance(TimeSpan.FromHours(30)));
        Assert.False(lauf.IsUeberschritten);
        Assert.Null(lauf.Erreicht);
    }
}
