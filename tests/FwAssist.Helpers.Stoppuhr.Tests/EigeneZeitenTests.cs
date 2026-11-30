namespace FwAssist.Helpers.Stoppuhr.Tests;

public class EigeneZeitenTests
{
    [Theory]
    [InlineData("3:10", 190)]
    [InlineData(" 03:10 ", 190)]
    [InlineData("0:01", 1)]
    [InlineData("99:59", 5999)]
    public void A_hoechstzeit_reads_as_minutes_and_seconds(string text, int seconds)
    {
        Assert.True(EigeneZeiten.TryParseHoechstzeit(text, out var zeit));
        Assert.Equal(TimeSpan.FromSeconds(seconds), zeit);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void An_empty_hoechstzeit_means_none(string? text)
    {
        Assert.True(EigeneZeiten.TryParseHoechstzeit(text, out var zeit));
        Assert.Null(zeit);
    }

    [Theory]
    [InlineData("190")]
    [InlineData("3:60")]
    [InlineData("3:1")]
    [InlineData("0:00")]
    [InlineData("100:00")]
    [InlineData("-1:00")]
    [InlineData("3,10")]
    [InlineData("x3:10")]
    [InlineData("3:10x")]
    public void Anything_else_is_no_hoechstzeit(string text)
    {
        Assert.False(EigeneZeiten.TryParseHoechstzeit(text, out var zeit));
        Assert.Null(zeit);
    }

    [Fact]
    public void Marks_read_with_their_text_sorted_by_time()
    {
        Assert.True(EigeneZeiten.TryParseMarken("2:00, 1:30 Wasser am Verteiler", out var marken, out var error));

        Assert.Equal(
            [new Zeitmarke(TimeSpan.FromSeconds(90), "Wasser am Verteiler"), new Zeitmarke(TimeSpan.FromSeconds(120), EigeneZeiten.MarkeText)],
            marken);
        Assert.Equal(string.Empty, error);
    }

    [Theory]
    [InlineData("1:30 – Wasser")]
    [InlineData("1:30 - Wasser")]
    [InlineData("1:30   Wasser  ")]
    public void A_dash_after_the_time_is_not_part_of_the_text(string text)
    {
        Assert.True(EigeneZeiten.TryParseMarken(text, out var marken, out _));
        Assert.Equal("Wasser", Assert.Single(marken).Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" , ,")]
    public void No_marks_is_valid(string? text)
    {
        Assert.True(EigeneZeiten.TryParseMarken(text, out var marken, out var error));
        Assert.Empty(marken);
        Assert.Equal(string.Empty, error);
    }

    [Fact]
    public void An_entry_without_a_time_is_named_in_the_error()
    {
        Assert.False(EigeneZeiten.TryParseMarken("1:30 Wasser, Verteiler 2:00", out var marken, out var error));

        Assert.Empty(marken);
        Assert.StartsWith("„Verteiler 2:00“ beginnt nicht mit einer Zeit.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Twenty_marks_are_the_most()
    {
        var twenty = string.Join(", ", Enumerable.Range(1, EigeneZeiten.MaxMarken).Select(m => $"{m}:00"));
        Assert.True(EigeneZeiten.TryParseMarken(twenty, out var marken, out _));
        Assert.Equal(EigeneZeiten.MaxMarken, marken.Count);

        Assert.False(EigeneZeiten.TryParseMarken(twenty + ", 21:00", out marken, out var error));
        Assert.Empty(marken);
        Assert.Equal("Höchstens 20 Zeitmarken.", error);
    }

    [Fact]
    public void The_own_times_are_a_vorgabe_without_start_or_source()
    {
        Zeitmarke[] marken = [new(TimeSpan.FromMinutes(1), "Wasser")];

        var vorgabe = EigeneZeiten.Vorgabe(TimeSpan.FromMinutes(4), marken);

        Assert.Equal(EigeneZeiten.Id, vorgabe.Id);
        Assert.Equal("EIGENE", vorgabe.Label);
        Assert.Equal(TimeSpan.FromMinutes(4), vorgabe.Hoechstzeit);
        Assert.Same(marken, vorgabe.Marken);
        Assert.Equal(string.Empty, vorgabe.Start);
        Assert.Equal(string.Empty, vorgabe.Source);
    }
}
