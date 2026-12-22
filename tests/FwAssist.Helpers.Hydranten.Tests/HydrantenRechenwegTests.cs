using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Hydranten.Tests;

public class HydrantenRechenwegTests
{
    private static readonly WaterPoint Hydrant = new(new GeoPoint(48.1785, 11.2555), WaterPointKind.Hydrant, string.Empty);

    private static readonly Route Weg = new([new GeoPoint(48.17, 11.25), new GeoPoint(48.171, 11.25)], 176.4, 6.6, Hydrant.Position, [], []);

    public static TheoryData<int, int?> Rows => new()
    {
        { 120, null },
        { 15, null },
        { 120, 183 },
        { 95, 605 },
        { 20, 20 },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void Every_figure_of_a_row_appears_in_its_rechenweg(int metres, int? weg)
    {
        var row = new HydrantRow(Hydrant, metres, 1, weg, weg is null ? null : Weg);

        var text = string.Join(" ", HydrantenRechenweg.Zeilen(row));

        Assert.Contains($"{Formatting.Number(row.Metres)} m", text, StringComparison.Ordinal);
        Assert.Contains($"aufgerundet {Formatting.Number(row.BSchlaeuche)}.", text, StringComparison.Ordinal);
        if (row.WegMetres is { } w)
        {
            Assert.Contains($"Schlauchweg: {Formatting.Number(w)} m", text, StringComparison.Ordinal);
        }
    }

    // The card shows ErgebnisText and NebenText (#261): every number in them is worked through.
    [Theory]
    [MemberData(nameof(Rows))]
    public void Every_number_on_the_card_appears_in_its_rechenweg(int metres, int? weg)
    {
        var row = new HydrantRow(Hydrant, metres, 0, weg, weg is null ? null : Weg);

        var text = string.Join(" ", HydrantenRechenweg.Zeilen(row));

        foreach (var number in System.Text.RegularExpressions.Regex.Matches(row.ErgebnisText + " " + row.NebenText, @"\d[\d.]*").Select(m => m.Value))
        {
            Assert.Contains(number, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Each_step_starts_from_the_rounded_metres_the_screen_shows()
    {
        var row = new HydrantRow(Hydrant, 120, 1, 183, Weg);

        Assert.Equal(
            [
                "Schlauchweg: 183 m über Straßen und Wege, davon 7 m vom Weg zum Hydranten.",
                "B-Schläuche: 183 m ÷ 20 m = 9,2, aufgerundet 10.",
                "Luftlinie zum Vergleich: 120 m.",
            ],
            HydrantenRechenweg.Zeilen(row));
    }

    [Fact]
    public void Without_a_schlauchweg_the_luftlinie_is_the_least_it_takes()
    {
        Assert.Equal(
            [
                "Luftlinie: 120 m, die gerade Linie über Grund. Ein Schlauchweg ist nicht berechnet.",
                "B-Schläuche: 120 m ÷ 20 m = 6,0, aufgerundet 6. Die Leitung ist länger, darum mindestens.",
            ],
            HydrantenRechenweg.Zeilen(new HydrantRow(Hydrant, 120, 1)));
    }

    [Fact]
    public void Before_a_hydrant_is_chosen_the_rule_is_shown() =>
        Assert.Same(HydrantenRechenweg.Regel, HydrantenRechenweg.Zeilen(null));

    [Fact]
    public void The_rule_names_the_length_of_a_b_schlauch() =>
        Assert.Contains(HydrantenRechenweg.Regel, z => z.Contains($"÷ {Schlauchbedarf.BSchlauchLaenge} m je B-Schlauch", StringComparison.Ordinal));
}
