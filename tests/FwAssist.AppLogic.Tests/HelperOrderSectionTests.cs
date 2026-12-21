using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public class HelperOrderSectionTests
{
    // Two Bereiche, as the overview groups them: Brand with two helpers, Allgemein with three.
    private readonly IReadOnlyList<IHelperModule> _modules =
    [
        new TestModule("schaum", "Schaummittel", HelperCategory.Brand),
        new TestModule("hydranten", "Hydrantenkarte", HelperCategory.Brand),
        new TestModule("stoppuhr", "Stoppuhr"),
        new TestModule("funk", "Funkalphabet"),
        new TestModule("dekon", "Dekon-Platz"),
    ];

    private readonly InMemoryHelperSettings _settings = new();
    private readonly List<IReadOnlyList<string>> _heard = [];

    private HelperOrderSection Section() => new(_modules, _settings, _heard.Add);

    private static IEnumerable<string> Ids(IEnumerable<IHelperModule> modules) => modules.Select(m => m.Id);

    private static IEnumerable<string> Titles(HelperOrderGroup group) => group.Rows.Select(r => r.Title);

    private static HelperOrderGroup Allgemein(HelperOrderSection section) =>
        section.Groups.Single(g => g.Id == HelperCategory.Allgemein.Id);

    [Fact]
    public void Without_a_stored_order_the_bereiche_and_helpers_keep_the_order_the_app_ships_with()
    {
        var section = Section();

        Assert.Equal(["Brand", "Allgemein"], section.Groups.Select(g => g.Title));
        Assert.Equal(["Schaummittel", "Hydrantenkarte"], Titles(section.Groups[0]));
        Assert.Equal(["Stoppuhr", "Funkalphabet", "Dekon-Platz"], Titles(section.Groups[1]));
    }

    // The overview put a Bereich where its first helper stood, Einstellungen showed the flat list (#257).
    [Fact]
    public void A_stored_order_that_mixes_the_bereiche_shows_as_the_overview_shows_it()
    {
        _settings.Set(HelperOrderSection.SettingsKey, "stoppuhr,schaum,funk,hydranten,dekon");

        var section = Section();

        Assert.Equal(["Allgemein", "Brand"], section.Groups.Select(g => g.Title));
        Assert.Equal(["stoppuhr", "funk", "dekon", "schaum", "hydranten"], section.Ids);
    }

    [Fact]
    public void Arrange_keeps_a_bereichs_helpers_together_where_its_first_helper_stands() =>
        Assert.Equal(
            ["stoppuhr", "funk", "dekon", "schaum", "hydranten"],
            Ids(HelperOrderSection.Arrange(_modules, "stoppuhr,schaum,funk,hydranten,dekon")));

    // The overview and Einstellungen read the same stored order and show it the same (#257).
    [Fact]
    public void Einstellungen_shows_the_bereiche_and_helpers_in_the_order_of_the_overview()
    {
        _settings.Set(HelperOrderSection.SettingsKey, "funk,hydranten,stoppuhr,schaum,dekon");
        var home = new HomeViewModel(
            HelperOrderSection.Arrange(_modules, _settings.Get(HelperOrderSection.SettingsKey)),
            _settings,
            _ => { },
            () => { },
            () => { });

        var section = Section();

        Assert.Equal(home.Groups.Select(g => g.Id), section.Groups.Select(g => g.Id));
        Assert.Equal(home.Groups.SelectMany(g => g.Tiles).Select(t => t.Id), section.Ids);
    }

    [Fact]
    public void Moving_a_bereich_takes_its_helpers_along_in_their_order_and_tells_the_overview()
    {
        var section = Section();
        section.Move(Allgemein(section), 2, 0);
        _heard.Clear();

        section.MoveGroup(1, 0);

        Assert.Equal(["dekon", "stoppuhr", "funk", "schaum", "hydranten"], section.Ids);
        Assert.Equal("dekon,stoppuhr,funk,schaum,hydranten", _settings.Get(HelperOrderSection.SettingsKey));
        Assert.Equal(["dekon", "stoppuhr", "funk", "schaum", "hydranten"], Assert.Single(_heard));
    }

    [Fact]
    public void Dropping_a_helper_moves_it_inside_its_bereich_and_stores_the_order()
    {
        var section = Section();

        section.Move(Allgemein(section), 2, 0);

        Assert.Equal(["Dekon-Platz", "Stoppuhr", "Funkalphabet"], Titles(Allgemein(section)));
        Assert.Equal("schaum,hydranten,dekon,stoppuhr,funk", _settings.Get(HelperOrderSection.SettingsKey));
        Assert.Equal(["schaum", "hydranten", "dekon", "stoppuhr", "funk"], Assert.Single(_heard));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(3, 0)]
    [InlineData(0, 3)]
    public void A_drop_on_the_same_place_or_outside_the_list_changes_and_stores_nothing(int from, int to)
    {
        var section = Section();

        section.Move(Allgemein(section), from, to);
        section.MoveGroup(from - 1, to - 1);

        Assert.Equal(["schaum", "hydranten", "stoppuhr", "funk", "dekon"], section.Ids);
        Assert.Null(_settings.Get(HelperOrderSection.SettingsKey));
        Assert.Empty(_heard);
    }

    [Fact]
    public void A_drop_in_a_bereich_of_another_section_changes_nothing()
    {
        var section = Section();

        section.Move(Allgemein(Section()), 0, 1);

        Assert.Equal(["schaum", "hydranten", "stoppuhr", "funk", "dekon"], section.Ids);
        Assert.Empty(_heard);
    }

    [Fact]
    public void A_stored_order_comes_back_after_the_process_died()
    {
        var section = Section();
        section.MoveGroup(0, 1);
        section.Move(Allgemein(section), 2, 1);

        Assert.Equal(["stoppuhr", "dekon", "funk", "schaum", "hydranten"], Section().Ids);
    }

    [Fact]
    public void Reset_restores_the_shipped_order_and_stores_none()
    {
        var section = Section();
        section.MoveGroup(1, 0);
        section.Move(Allgemein(section), 2, 1);

        section.ResetCommand.Execute(null);

        Assert.Equal(["schaum", "hydranten", "stoppuhr", "funk", "dekon"], section.Ids);
        Assert.Equal(["Brand", "Allgemein"], section.Groups.Select(g => g.Title));
        Assert.Equal(string.Empty, _settings.Get(HelperOrderSection.SettingsKey));
        Assert.Equal(["schaum", "hydranten", "stoppuhr", "funk", "dekon"], _heard[^1]);
    }

    [Fact]
    public void While_a_row_is_dragged_reset_is_neither_offered_nor_carried_out()
    {
        var section = Section();
        section.MoveGroup(1, 0);
        var raised = 0;
        section.ResetCommand.CanExecuteChanged += (_, _) => raised++;

        section.IsDragging = true;
        Assert.False(section.ResetCommand.CanExecute(null));
        section.ResetCommand.Execute(null);

        Assert.Equal(["stoppuhr", "funk", "dekon", "schaum", "hydranten"], section.Ids);
        Assert.True(raised > 0);

        section.IsDragging = false;
        Assert.True(section.ResetCommand.CanExecute(null));
    }

    [Fact]
    public void A_helper_new_in_an_update_goes_at_the_end_of_its_bereich() =>
        Assert.Equal(
            ["schaum", "hydranten", "dekon", "stoppuhr", "funk"],
            Ids(HelperOrderSection.Arrange(_modules, "schaum,dekon,stoppuhr")));

    [Fact]
    public void A_stored_id_no_helper_claims_any_more_is_skipped() =>
        Assert.Equal(
            ["funk", "stoppuhr", "dekon", "hydranten", "schaum"],
            Ids(HelperOrderSection.Arrange(_modules, "gone,funk,stoppuhr,dekon,hydranten,schaum")));

    [Fact]
    public void A_stored_id_given_twice_counts_once() =>
        Assert.Equal(
            ["dekon", "stoppuhr", "funk", "schaum", "hydranten"],
            Ids(HelperOrderSection.Arrange(_modules, "dekon,dekon,stoppuhr,funk,schaum,hydranten")));

    [Theory]
    [InlineData(2, 0.0, 2)]
    [InlineData(2, 29.0, 2)]
    [InlineData(2, 30.0, 3)]
    [InlineData(2, -30.0, 1)]
    [InlineData(2, -31.0, 1)]
    [InlineData(2, -90.0, 0)]
    [InlineData(2, 119.0, 4)]
    [InlineData(2, -600.0, 0)]
    [InlineData(2, 600.0, 4)]
    [InlineData(4, 1e12, 4)]
    public void A_dragged_row_lands_one_place_per_row_height_passed_and_stays_in_the_list(int from, double offset, int expected) =>
        Assert.Equal(expected, HelperOrderSection.DropPlace(from, offset, [60, 60, 60, 60, 60]));

    // Bereiche of more helpers are taller: one is passed once the dragged one covers half of it.
    [Theory]
    [InlineData(0, 19.0, 0)]
    [InlineData(0, 20.0, 1)]
    [InlineData(0, 159.0, 1)]
    [InlineData(0, 160.0, 2)]
    [InlineData(2, -19.0, 2)]
    [InlineData(2, -20.0, 1)]
    [InlineData(2, -109.0, 1)]
    [InlineData(2, -110.0, 0)]
    public void A_dragged_bereich_passes_another_once_it_covers_half_of_it(int from, double offset, int expected) =>
        Assert.Equal(expected, HelperOrderSection.DropPlace(from, offset, [140, 40, 240]));

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void A_row_of_no_height_stays_put(double rowHeight) =>
        Assert.Equal(2, HelperOrderSection.DropPlace(2, 200, [60, 60, rowHeight, 60, 60]));

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void A_row_outside_the_list_stays_put(int from) =>
        Assert.Equal(from, HelperOrderSection.DropPlace(from, 200, [60, 60, 60, 60, 60]));

    [Fact]
    public void A_lost_finger_position_stays_put() =>
        Assert.Equal(2, HelperOrderSection.DropPlace(2, double.NaN, [60, 60, 60, 60, 60]));

    // Dragging needs a finger that can hold and pull. The arrows do the same one place at a time (#129).
    [Fact]
    public void The_arrows_move_a_helper_one_place_inside_its_bereich_store_it_and_tell_the_overview()
    {
        var section = Section();
        var allgemein = Allgemein(section);

        section.MoveDownCommand.Execute(allgemein.Rows[0]);

        Assert.Equal(["Funkalphabet", "Stoppuhr", "Dekon-Platz"], Titles(allgemein));
        Assert.Equal("schaum,hydranten,funk,stoppuhr,dekon", _settings.Get(HelperOrderSection.SettingsKey));
        Assert.Equal(["schaum", "hydranten", "funk", "stoppuhr", "dekon"], _heard[^1]);

        section.MoveUpCommand.Execute(allgemein.Rows[2]);

        Assert.Equal(["Funkalphabet", "Dekon-Platz", "Stoppuhr"], Titles(allgemein));
    }

    [Fact]
    public void The_arrows_of_a_bereich_move_it_with_its_helpers()
    {
        var reader = new FakeScreenReader();
        var section = new HelperOrderSection(_modules, _settings, _heard.Add, reader);

        section.MoveGroupUpCommand.Execute(Allgemein(section));

        Assert.Equal(["stoppuhr", "funk", "dekon", "schaum", "hydranten"], section.Ids);
        Assert.Equal(["Bereich Allgemein, Platz 1 von 2"], reader.Said);

        section.MoveGroupDownCommand.Execute(Allgemein(section));

        Assert.Equal(["schaum", "hydranten", "stoppuhr", "funk", "dekon"], section.Ids);
    }

    // A helper's arrows end at its Bereich: it cannot leave the group the overview shows it in.
    [Fact]
    public void A_helper_cannot_leave_its_bereich()
    {
        var section = Section();
        var brand = section.Groups[0];
        var allgemein = Allgemein(section);

        Assert.False(section.MoveUpCommand.CanExecute(brand.Rows[0]));
        Assert.True(section.MoveDownCommand.CanExecute(brand.Rows[0]));
        Assert.False(section.MoveDownCommand.CanExecute(brand.Rows[1]));
        Assert.False(section.MoveUpCommand.CanExecute(allgemein.Rows[0]));
        Assert.True(section.MoveUpCommand.CanExecute(allgemein.Rows[1]));
        Assert.True(section.MoveDownCommand.CanExecute(allgemein.Rows[1]));
        Assert.False(section.MoveDownCommand.CanExecute(allgemein.Rows[2]));
        Assert.False(section.MoveUpCommand.CanExecute(null));
        Assert.False(section.MoveDownCommand.CanExecute(null));

        section.MoveDownCommand.Execute(brand.Rows[1]);
        section.MoveUpCommand.Execute(allgemein.Rows[0]);
        section.MoveDownCommand.Execute(new HelperOrderRow("fremd", "Fremd"));

        Assert.Equal(["schaum", "hydranten", "stoppuhr", "funk", "dekon"], section.Ids);
        Assert.Empty(_heard);
    }

    [Fact]
    public void The_first_bereich_cannot_go_up_and_the_last_cannot_go_down()
    {
        var section = Section();

        Assert.False(section.MoveGroupUpCommand.CanExecute(section.Groups[0]));
        Assert.True(section.MoveGroupDownCommand.CanExecute(section.Groups[0]));
        Assert.True(section.MoveGroupUpCommand.CanExecute(section.Groups[1]));
        Assert.False(section.MoveGroupDownCommand.CanExecute(section.Groups[1]));
        Assert.False(section.MoveGroupUpCommand.CanExecute(null));
        Assert.False(section.MoveGroupDownCommand.CanExecute(null));
        Assert.False(section.MoveGroupDownCommand.CanExecute(Section().Groups[0]));

        section.MoveGroupUpCommand.Execute(section.Groups[0]);
        section.MoveGroupDownCommand.Execute(section.Groups[1]);
        section.MoveGroupDownCommand.Execute(Section().Groups[0]);

        Assert.Equal(["schaum", "hydranten", "stoppuhr", "funk", "dekon"], section.Ids);
        Assert.Empty(_heard);
    }

    [Fact]
    public void A_move_tells_the_arrows_that_other_rows_and_bereiche_are_first_and_last_now()
    {
        var section = Section();
        var up = 0;
        var down = 0;
        var groupUp = 0;
        var groupDown = 0;
        section.MoveUpCommand.CanExecuteChanged += (_, _) => up++;
        section.MoveDownCommand.CanExecuteChanged += (_, _) => down++;
        section.MoveGroupUpCommand.CanExecuteChanged += (_, _) => groupUp++;
        section.MoveGroupDownCommand.CanExecuteChanged += (_, _) => groupDown++;
        var stoppuhr = Allgemein(section).Rows[0];

        section.MoveDownCommand.Execute(stoppuhr);
        section.MoveGroupUpCommand.Execute(Allgemein(section));

        Assert.True(up > 0);
        Assert.True(down > 0);
        Assert.True(groupUp > 0);
        Assert.True(groupDown > 0);
        Assert.True(section.MoveUpCommand.CanExecute(stoppuhr));
        Assert.False(section.MoveGroupUpCommand.CanExecute(Allgemein(section)));
    }

    [Fact]
    public void The_arrows_rest_while_a_row_is_being_dragged()
    {
        var section = Section();
        section.IsDragging = true;

        Assert.False(section.MoveDownCommand.CanExecute(Allgemein(section).Rows[0]));
        Assert.False(section.MoveUpCommand.CanExecute(Allgemein(section).Rows[1]));
        Assert.False(section.MoveGroupDownCommand.CanExecute(section.Groups[0]));
        Assert.False(section.MoveGroupUpCommand.CanExecute(section.Groups[1]));

        section.MoveGroupUpCommand.Execute(section.Groups[1]);

        Assert.Equal(["schaum", "hydranten", "stoppuhr", "funk", "dekon"], section.Ids);
    }

    [Fact]
    public void A_screen_reader_hears_where_the_helper_went_inside_its_bereich()
    {
        var reader = new FakeScreenReader();
        var section = new HelperOrderSection(_modules, _settings, _heard.Add, reader);

        section.MoveDownCommand.Execute(Allgemein(section).Rows[0]);
        section.Move(Allgemein(section), 0, 2);

        Assert.Equal(["Stoppuhr, Platz 2 von 3"], reader.Said);
    }

    [Fact]
    public void Each_row_and_bereich_names_its_arrows_and_its_grip_for_a_screen_reader()
    {
        var section = Section();
        var row = Allgemein(section).Rows[1];
        var group = section.Groups[0];

        Assert.Equal("Funkalphabet nach oben", row.UpName);
        Assert.Equal("Funkalphabet nach unten", row.DownName);
        Assert.Equal("Funkalphabet verschieben", row.DragName);
        Assert.Equal("Bereich Brand nach oben", group.UpName);
        Assert.Equal("Bereich Brand nach unten", group.DownName);
        Assert.Equal("Bereich Brand verschieben", group.DragName);
    }

    [Fact]
    public void The_second_helper_goes_up_to_the_first_place_of_its_bereich()
    {
        var reader = new FakeScreenReader();
        var section = new HelperOrderSection(_modules, _settings, _heard.Add, reader);

        section.MoveUpCommand.Execute(Allgemein(section).Rows[1]);

        Assert.Equal(["Funkalphabet", "Stoppuhr", "Dekon-Platz"], Titles(Allgemein(section)));
        Assert.Equal(["Funkalphabet, Platz 1 von 3"], reader.Said);
    }

    // A command can be executed past its CanExecute; nothing may move and nothing may be said.
    [Fact]
    public void An_arrow_that_cannot_move_its_helper_or_bereich_says_nothing()
    {
        var reader = new FakeScreenReader();
        var section = new HelperOrderSection(_modules, _settings, _heard.Add, reader);
        var allgemein = Allgemein(section);

        section.MoveUpCommand.Execute(allgemein.Rows[0]);
        section.MoveDownCommand.Execute(allgemein.Rows[2]);
        section.MoveDownCommand.Execute(new HelperOrderRow("fremd", "Fremd"));
        section.MoveUpCommand.Execute(new HelperOrderRow("fremd", "Fremd"));
        section.MoveDownCommand.Execute(null);
        section.MoveGroupUpCommand.Execute(section.Groups[0]);
        section.MoveGroupDownCommand.Execute(section.Groups[1]);
        section.MoveGroupDownCommand.Execute(null);
        section.IsDragging = true;
        section.MoveDownCommand.Execute(allgemein.Rows[0]);
        section.MoveDownCommand.Execute(null);

        Assert.Equal(["schaum", "hydranten", "stoppuhr", "funk", "dekon"], section.Ids);
        Assert.Empty(_heard);
        Assert.Empty(reader.Said);
    }

    // An order built tap by tap was gone with one tap on REIHENFOLGE ZURÜCKSETZEN (#129).
    [Fact]
    public void Reset_can_be_taken_back_and_stores_the_order_again()
    {
        var reader = new FakeScreenReader();
        var section = new HelperOrderSection(_modules, _settings, _heard.Add, reader);
        Assert.False(section.CanUndoReset);
        Assert.False(section.UndoResetCommand.CanExecute(null));
        section.MoveGroup(1, 0);
        section.Move(Allgemein(section), 2, 0);
        Assert.False(section.CanUndoReset);

        section.ResetCommand.Execute(null);

        Assert.True(section.CanUndoReset);
        Assert.True(section.UndoResetCommand.CanExecute(null));

        _heard.Clear();
        section.UndoResetCommand.Execute(null);

        Assert.Equal(["dekon", "stoppuhr", "funk", "schaum", "hydranten"], section.Ids);
        Assert.Equal(["Allgemein", "Brand"], section.Groups.Select(g => g.Title));
        Assert.Equal("dekon,stoppuhr,funk,schaum,hydranten", _settings.Get(HelperOrderSection.SettingsKey));
        Assert.Equal(["dekon", "stoppuhr", "funk", "schaum", "hydranten"], Assert.Single(_heard));
        Assert.False(section.CanUndoReset);
        Assert.Equal(HelperOrderSection.UndoneText, reader.Said[^1]);
        Assert.False(section.MoveGroupUpCommand.CanExecute(section.Groups[0]));
        Assert.True(section.MoveGroupUpCommand.CanExecute(section.Groups[1]));
    }

    [Fact]
    public void A_move_after_the_reset_ends_the_offer()
    {
        var section = Section();
        section.MoveGroup(1, 0);
        section.ResetCommand.Execute(null);

        section.Move(Allgemein(section), 0, 1);

        Assert.False(section.CanUndoReset);
        section.UndoResetCommand.Execute(null);
        Assert.Equal(["schaum", "hydranten", "funk", "stoppuhr", "dekon"], section.Ids);
    }

    [Fact]
    public void A_reset_of_the_shipped_order_offers_nothing_and_leaves_an_earlier_offer_standing()
    {
        var section = Section();
        section.ResetCommand.Execute(null);
        Assert.False(section.CanUndoReset);
        section.MoveGroup(1, 0);
        section.ResetCommand.Execute(null);

        section.ResetCommand.Execute(null);

        Assert.True(section.CanUndoReset);
        section.UndoResetCommand.Execute(null);
        Assert.Equal(["stoppuhr", "funk", "dekon", "schaum", "hydranten"], section.Ids);
    }

    [Fact]
    public void A_reset_is_not_taken_back_while_a_row_is_dragged()
    {
        var section = Section();
        section.MoveGroup(1, 0);
        section.ResetCommand.Execute(null);
        var raised = 0;
        section.UndoResetCommand.CanExecuteChanged += (_, _) => raised++;

        section.IsDragging = true;

        Assert.Equal(1, raised);
        Assert.False(section.UndoResetCommand.CanExecute(null));
        section.UndoResetCommand.Execute(null);
        Assert.Equal(["schaum", "hydranten", "stoppuhr", "funk", "dekon"], section.Ids);

        section.IsDragging = false;
        section.UndoResetCommand.Execute(null);

        Assert.Equal(["stoppuhr", "funk", "dekon", "schaum", "hydranten"], section.Ids);
    }
}
