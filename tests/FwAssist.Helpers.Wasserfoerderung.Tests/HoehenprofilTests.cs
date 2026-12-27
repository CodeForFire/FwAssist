using static FwAssist.Helpers.Wasserfoerderung.Tests.Beispiele;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

public class HoehenprofilTests
{
    [Fact]
    public void Between_two_heights_the_slope_is_even_and_rounded_to_a_tenth()
    {
        var profil = Hoehenprofil.Durch([(0, 100), (30, 101)]);

        Assert.Equal(0.3m, profil.Unterschied(0, 10));
        Assert.Equal(1m, profil.Unterschied(0, 30));
        Assert.Equal(-1m, profil.Unterschied(30, 0));
        Assert.Equal(0, profil.MeterOhneHoehe);
    }

    [Fact]
    public void A_gap_in_the_heights_is_bridged_evenly_and_counted()
    {
        var profil = Hoehenprofil.Durch([(0, 100), (100, 100), (200, null), (300, 120), (400, 120)]);

        Assert.Equal(10m, profil.Unterschied(0, 200));
        Assert.Equal(200, profil.MeterOhneHoehe);
        Assert.Contains(Foerderhinweise.Zu(Pumpenplaner.Plane(Auftrag(), profil)), h => h.StartsWith("Für 200\u00A0m", StringComparison.Ordinal));
    }

    [Fact]
    public void Before_the_first_and_after_the_last_height_the_route_is_level()
    {
        var profil = Hoehenprofil.Durch([(0, null), (100, 100), (200, 110), (300, null)]);

        Assert.Equal(0m, profil.Unterschied(0, 100));
        Assert.Equal(10m, profil.Unterschied(100, 200));
        Assert.Equal(0m, profil.Unterschied(200, 300));
        Assert.Equal(200, profil.MeterOhneHoehe);
    }

    [Fact]
    public void Without_any_height_the_route_is_flat_and_says_so()
    {
        var profil = Hoehenprofil.Durch([(0, null), (250.2, null)]);

        Assert.Equal(251, profil.Laenge);
        Assert.Equal(0m, profil.Unterschied(0, 251));
        Assert.Contains(Foerderhinweise.Zu(Pumpenplaner.Plane(Auftrag(), profil)), h => h.StartsWith("Ohne Höhen gerechnet", StringComparison.Ordinal));
    }
}
