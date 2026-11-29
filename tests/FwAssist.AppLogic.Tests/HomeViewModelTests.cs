using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.AppLogic.Tests;

public class HomeViewModelTests
{
    private static readonly TestModule Schaum = new("schaum", "Schaummittel", HelperCategory.Brand);
    private static readonly TestModule Hydrant = new("hydrant", "Hydrantenkarte", HelperCategory.Brand);
    private static readonly TestModule Rth = new("rth", "RTH-Landeplatz", HelperCategory.Thl);
    private static readonly TestModule Uhr = new("uhr", "Stoppuhr", HelperCategory.Allgemein);

    private static HomeViewModel Home(IHelperSettings settings, params IHelperModule[] modules) =>
        new(modules, settings, _ => { }, () => { }, () => { });

    // One line per group, "Heading: tile, tile".
    private static List<string> Shown(HomeViewModel home) =>
        home.Groups.Select(g => g.Title + ": " + string.Join(", ", g.Tiles.Select(t => t.Title))).ToList();

    [Fact]
    public void Each_group_stands_where_its_first_helper_stands_and_keeps_its_helpers_in_order()
    {
        var home = Home(new InMemoryHelperSettings(), Rth, Schaum, Uhr, Hydrant);

        Assert.Equal(
            ["THL: RTH-Landeplatz", "Brand: Schaummittel, Hydrantenkarte", "Allgemein: Stoppuhr"],
            Shown(home));
    }

    [Fact]
    public void Every_group_starts_unfolded()
    {
        var home = Home(new InMemoryHelperSettings(), Schaum, Rth, Uhr);

        Assert.All(home.Groups, g => Assert.True(g.IsExpanded));
    }

    [Fact]
    public void A_folded_group_stays_folded_after_a_restart_and_the_others_stay_unfolded()
    {
        var settings = new InMemoryHelperSettings();
        var first = Home(settings, Schaum, Rth, Uhr);

        first.Groups[1].IsExpanded = false;
        var restarted = Home(settings, Schaum, Rth, Uhr);

        Assert.Equal("thl", settings.Get(HomeViewModel.FoldedKey));
        Assert.Equal([true, false, true], restarted.Groups.Select(g => g.IsExpanded));
    }

    [Fact]
    public void Unfolding_the_last_folded_group_stores_that_nothing_is_folded()
    {
        var settings = new InMemoryHelperSettings();
        var home = Home(settings, Schaum, Rth);
        home.Groups[0].IsExpanded = false;

        home.Groups[0].IsExpanded = true;

        Assert.Equal(string.Empty, settings.Get(HomeViewModel.FoldedKey));
        Assert.All(Home(settings, Schaum, Rth).Groups, g => Assert.True(g.IsExpanded));
    }

    [Fact]
    public void A_stored_category_no_helper_uses_any_more_is_ignored()
    {
        var settings = new InMemoryHelperSettings();
        settings.Set(HomeViewModel.FoldedKey, "weg,brand");

        var home = Home(settings, Schaum, Uhr);

        Assert.Equal([false, true], home.Groups.Select(g => g.IsExpanded));
    }

    [Fact]
    public void Arranging_moves_the_groups_with_their_first_helper_and_keeps_a_fold()
    {
        var home = Home(new InMemoryHelperSettings(), Schaum, Hydrant, Rth, Uhr);
        var brand = home.Groups[0];
        brand.IsExpanded = false;

        home.Arrange(["uhr", "hydrant", "rth"]);

        Assert.Equal(
            ["Allgemein: Stoppuhr", "Brand: Hydrantenkarte, Schaummittel", "THL: RTH-Landeplatz"],
            Shown(home));
        Assert.Same(brand, home.Groups[1]);
        Assert.False(brand.IsExpanded);
    }

    [Fact]
    public void Arranging_with_an_unknown_or_repeated_id_skips_it()
    {
        var home = Home(new InMemoryHelperSettings(), Schaum, Rth, Uhr);

        home.Arrange(["weg", "rth", "rth"]);

        Assert.Equal(
            ["THL: RTH-Landeplatz", "Brand: Schaummittel", "Allgemein: Stoppuhr"],
            Shown(home));
    }

    [Fact]
    public void A_tile_opens_its_helper()
    {
        var opened = new List<string>();
        var home = new HomeViewModel([Schaum, Rth], new InMemoryHelperSettings(), opened.Add, () => { }, () => { });

        home.Groups[1].Tiles[0].OpenCommand.Execute(null);

        Assert.Equal(["rth"], opened);
    }
}
