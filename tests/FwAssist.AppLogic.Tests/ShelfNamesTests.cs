using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.AppLogic.Tests;

public sealed class ShelfNamesTests
{
    private static readonly DateTimeOffset Sync = new(2026, 12, 3, 14, 20, 0, TimeSpan.Zero);

    private static ShelfWehr Wehr(string id, string name, string link) => new(id, new ShareIndex(link, name, Sync, []));

    [Fact]
    public void Distinct_names_are_shown_as_they_are()
    {
        var names = ShelfNames.Of([
            Wehr("a", "FF Altstadt", "https://a.example/s/AAAAAAAAAAAAAAA"),
            Wehr("b", "FF Zweitdorf", "https://a.example/s/BBBBBBBBBBBBBBB"),
        ]);

        Assert.Equal("FF Altstadt", names["a"]);
        Assert.Equal("FF Zweitdorf", names["b"]);
    }

    [Fact]
    public void Same_name_on_two_servers_is_told_apart_by_the_server()
    {
        var names = ShelfNames.Of([
            Wehr("a", "Einsatzunterlagen", "https://a.example/s/AAAAAAAAAAAAAAA"),
            Wehr("b", "Einsatzunterlagen", "https://b.example/s/BBBBBBBBBBBBBBB"),
            Wehr("c", "FF Zweitdorf", "https://a.example/s/CCCCCCCCCCCCCCC"),
        ]);

        Assert.Equal("Einsatzunterlagen · a.example", names["a"]);
        Assert.Equal("Einsatzunterlagen · b.example", names["b"]);
        Assert.Equal("FF Zweitdorf", names["c"]);
    }

    [Fact]
    public void Same_name_on_the_same_server_is_numbered_in_id_order()
    {
        var names = ShelfNames.Of([
            Wehr("b", "Einsatzunterlagen", "https://a.example/s/BBBBBBBBBBBBBBB"),
            Wehr("a", "Einsatzunterlagen", "https://a.example/s/AAAAAAAAAAAAAAA"),
        ]);

        Assert.Equal("Einsatzunterlagen · a.example", names["a"]);
        Assert.Equal("Einsatzunterlagen · a.example (2)", names["b"]);
    }

    [Fact]
    public void Names_differing_only_in_case_count_as_the_same()
    {
        var names = ShelfNames.Of([
            Wehr("a", "Einsatzunterlagen", "https://a.example/s/AAAAAAAAAAAAAAA"),
            Wehr("b", "EINSATZUNTERLAGEN", "https://b.example/s/BBBBBBBBBBBBBBB"),
        ]);

        Assert.Equal("Einsatzunterlagen · a.example", names["a"]);
        Assert.Equal("EINSATZUNTERLAGEN · b.example", names["b"]);
    }

    [Fact]
    public void A_number_never_repeats_a_name_already_taken()
    {
        var names = ShelfNames.Of([
            Wehr("a", "X · a.example (2)", "https://a.example/s/AAAAAAAAAAAAAAA"),
            Wehr("b", "X", "https://a.example/s/BBBBBBBBBBBBBBB"),
            Wehr("c", "X", "https://a.example/s/CCCCCCCCCCCCCCC"),
        ]);

        Assert.Equal(3, names.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal("X · a.example", names["b"]);
        Assert.Equal("X · a.example (3)", names["c"]);
    }

    [Fact]
    public void A_link_that_does_not_parse_never_shows_its_text()
    {
        var names = ShelfNames.Of([
            Wehr("a", "Einsatzunterlagen", "kaputt-SECRET"),
            Wehr("b", "Einsatzunterlagen", "kaputt-SECRET"),
        ]);

        Assert.Equal("Einsatzunterlagen", names["a"]);
        Assert.Equal("Einsatzunterlagen (2)", names["b"]);
        Assert.DoesNotContain(names.Values, n => n.Contains("SECRET", StringComparison.Ordinal));
    }
}
