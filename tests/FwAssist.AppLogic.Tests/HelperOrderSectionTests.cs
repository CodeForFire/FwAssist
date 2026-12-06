using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public class HelperOrderSectionTests
{
    private readonly IReadOnlyList<IHelperModule> _modules =
    [
        new TestModule("stoppuhr", "Stoppuhr"),
        new TestModule("funk", "Funkalphabet"),
        new TestModule("dekon", "Dekon-Platz"),
    ];

    private readonly InMemoryHelperSettings _settings = new();
    private readonly List<IReadOnlyList<string>> _heard = [];

    private HelperOrderSection Section() => new(_modules, _settings, _heard.Add);

    private static IEnumerable<string> Ids(IEnumerable<IHelperModule> modules) => modules.Select(m => m.Id);

    [Fact]
    public void Without_a_stored_order_the_helpers_keep_the_order_the_app_ships_with() =>
        Assert.Equal(["Stoppuhr", "Funkalphabet", "Dekon-Platz"], Section().Rows.Select(r => r.Title));

    [Fact]
    public void Dropping_the_last_helper_at_the_top_stores_the_new_order_and_tells_the_overview()
    {
        var section = Section();

        section.Move(2, 0);

        Assert.Equal(["dekon", "stoppuhr", "funk"], section.Ids);
        Assert.Equal("dekon,stoppuhr,funk", _settings.Get(HelperOrderSection.SettingsKey));
        Assert.Equal(["dekon", "stoppuhr", "funk"], Assert.Single(_heard));
    }

    [Fact]
    public void Dropping_the_first_helper_at_the_bottom_moves_the_others_up()
    {
        var section = Section();

        section.Move(0, 2);

        Assert.Equal(["funk", "dekon", "stoppuhr"], section.Ids);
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

        section.Move(from, to);

        Assert.Equal(["stoppuhr", "funk", "dekon"], section.Ids);
        Assert.Null(_settings.Get(HelperOrderSection.SettingsKey));
        Assert.Empty(_heard);
    }

    [Fact]
    public void A_stored_order_comes_back_after_the_process_died()
    {
        Section().Move(2, 1);

        Assert.Equal(["stoppuhr", "dekon", "funk"], Section().Ids);
    }

    [Fact]
    public void Reset_restores_the_shipped_order_and_stores_none()
    {
        var section = Section();
        section.Move(2, 0);
        section.Move(2, 1);

        section.ResetCommand.Execute(null);

        Assert.Equal(["stoppuhr", "funk", "dekon"], section.Ids);
        Assert.Equal(string.Empty, _settings.Get(HelperOrderSection.SettingsKey));
        Assert.Equal(["stoppuhr", "funk", "dekon"], _heard[^1]);
    }

    [Fact]
    public void While_a_row_is_dragged_reset_is_neither_offered_nor_carried_out()
    {
        var section = Section();
        section.Move(2, 0);
        var raised = 0;
        section.ResetCommand.CanExecuteChanged += (_, _) => raised++;

        section.IsDragging = true;
        Assert.False(section.ResetCommand.CanExecute(null));
        section.ResetCommand.Execute(null);

        Assert.Equal(["dekon", "stoppuhr", "funk"], section.Ids);
        Assert.Equal("dekon,stoppuhr,funk", _settings.Get(HelperOrderSection.SettingsKey));
        Assert.True(raised > 0);

        section.IsDragging = false;
        Assert.True(section.ResetCommand.CanExecute(null));
    }

    [Fact]
    public void A_helper_new_in_an_update_goes_at_the_end() =>
        Assert.Equal(["dekon", "stoppuhr", "funk"], Ids(HelperOrderSection.Arrange(_modules, "dekon,stoppuhr")));

    [Fact]
    public void A_stored_id_no_helper_claims_any_more_is_skipped() =>
        Assert.Equal(["funk", "stoppuhr", "dekon"], Ids(HelperOrderSection.Arrange(_modules, "gone,funk,stoppuhr,dekon")));

    [Fact]
    public void A_stored_id_given_twice_counts_once() =>
        Assert.Equal(["dekon", "stoppuhr", "funk"], Ids(HelperOrderSection.Arrange(_modules, "dekon,dekon,stoppuhr")));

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
        Assert.Equal(expected, HelperOrderSection.DropPlace(from, offset, rowHeight: 60, count: 5));

    [Theory]
    [InlineData(0.0, 5)]
    [InlineData(-1.0, 5)]
    [InlineData(60.0, 0)]
    public void A_row_of_no_height_or_an_empty_list_stays_put(double rowHeight, int count) =>
        Assert.Equal(2, HelperOrderSection.DropPlace(2, 200, rowHeight, count));

    [Fact]
    public void A_lost_finger_position_stays_put() =>
        Assert.Equal(2, HelperOrderSection.DropPlace(2, double.NaN, 60, 5));

    [Fact]
    public void The_handle_is_named_for_a_screen_reader() =>
        Assert.Equal("Stoppuhr verschieben", Section().Rows[0].DragName);

    // Dragging needs a finger that can hold and pull. The arrows do the same one place at a time (#129).
    [Fact]
    public void The_arrows_move_a_helper_one_place_store_it_and_tell_the_overview()
    {
        var section = Section();

        section.MoveDownCommand.Execute(section.Rows[0]);

        Assert.Equal(["Funkalphabet", "Stoppuhr", "Dekon-Platz"], section.Rows.Select(r => r.Title));
        Assert.Equal("funk,stoppuhr,dekon", _settings.Get(HelperOrderSection.SettingsKey));
        Assert.Equal(["funk", "stoppuhr", "dekon"], _heard[^1]);

        section.MoveUpCommand.Execute(section.Rows[2]);

        Assert.Equal(["Funkalphabet", "Dekon-Platz", "Stoppuhr"], section.Rows.Select(r => r.Title));
    }

    [Fact]
    public void The_first_helper_cannot_go_up_and_the_last_cannot_go_down()
    {
        var section = Section();

        Assert.False(section.MoveUpCommand.CanExecute(section.Rows[0]));
        Assert.True(section.MoveDownCommand.CanExecute(section.Rows[0]));
        Assert.True(section.MoveUpCommand.CanExecute(section.Rows[1]));
        Assert.True(section.MoveDownCommand.CanExecute(section.Rows[1]));
        Assert.True(section.MoveUpCommand.CanExecute(section.Rows[2]));
        Assert.False(section.MoveDownCommand.CanExecute(section.Rows[2]));
        Assert.False(section.MoveUpCommand.CanExecute(null));
        Assert.False(section.MoveDownCommand.CanExecute(null));

        section.MoveUpCommand.Execute(section.Rows[0]);
        section.MoveDownCommand.Execute(section.Rows[2]);
        section.MoveDownCommand.Execute(new HelperOrderRow("fremd", "Fremd"));

        Assert.Equal(["Stoppuhr", "Funkalphabet", "Dekon-Platz"], section.Rows.Select(r => r.Title));
        Assert.Empty(_heard);
    }

    [Fact]
    public void A_move_tells_the_arrows_that_other_rows_are_first_and_last_now()
    {
        var section = Section();
        var up = 0;
        var down = 0;
        section.MoveUpCommand.CanExecuteChanged += (_, _) => up++;
        section.MoveDownCommand.CanExecuteChanged += (_, _) => down++;
        var stoppuhr = section.Rows[0];

        section.MoveDownCommand.Execute(stoppuhr);

        Assert.True(up > 0);
        Assert.True(down > 0);
        Assert.True(section.MoveUpCommand.CanExecute(stoppuhr));
    }

    [Fact]
    public void The_arrows_rest_while_a_row_is_being_dragged()
    {
        var section = Section();
        section.IsDragging = true;

        Assert.False(section.MoveDownCommand.CanExecute(section.Rows[0]));
        Assert.False(section.MoveUpCommand.CanExecute(section.Rows[1]));
    }

    [Fact]
    public void A_screen_reader_hears_where_the_helper_went()
    {
        var reader = new FakeScreenReader();
        var section = new HelperOrderSection(_modules, _settings, _heard.Add, reader);

        section.MoveDownCommand.Execute(section.Rows[0]);
        section.Move(0, 2);

        Assert.Equal(["Stoppuhr, Platz 2 von 3"], reader.Said);
    }

    [Fact]
    public void Each_row_names_its_arrows_and_its_grip_for_a_screen_reader()
    {
        var row = Section().Rows[1];

        Assert.Equal("Funkalphabet nach oben", row.UpName);
        Assert.Equal("Funkalphabet nach unten", row.DownName);
        Assert.Equal("Funkalphabet verschieben", row.DragName);
    }

    [Fact]
    public void The_second_helper_goes_up_to_the_first_place()
    {
        var reader = new FakeScreenReader();
        var section = new HelperOrderSection(_modules, _settings, _heard.Add, reader);

        section.MoveUpCommand.Execute(section.Rows[1]);

        Assert.Equal(["Funkalphabet", "Stoppuhr", "Dekon-Platz"], section.Rows.Select(r => r.Title));
        Assert.Equal(["Funkalphabet, Platz 1 von 3"], reader.Said);
    }

    // A command can be executed past its CanExecute; nothing may move and nothing may be said.
    [Fact]
    public void An_arrow_that_cannot_move_its_helper_says_nothing()
    {
        var reader = new FakeScreenReader();
        var section = new HelperOrderSection(_modules, _settings, _heard.Add, reader);

        section.MoveUpCommand.Execute(section.Rows[0]);
        section.MoveDownCommand.Execute(section.Rows[2]);
        section.MoveDownCommand.Execute(new HelperOrderRow("fremd", "Fremd"));
        section.MoveUpCommand.Execute(new HelperOrderRow("fremd", "Fremd"));
        section.MoveDownCommand.Execute(null);
        section.IsDragging = true;
        section.MoveDownCommand.Execute(section.Rows[0]);
        section.MoveDownCommand.Execute(null);

        Assert.Equal(["Stoppuhr", "Funkalphabet", "Dekon-Platz"], section.Rows.Select(r => r.Title));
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
        section.Move(2, 0);
        section.Move(2, 1);
        Assert.False(section.CanUndoReset);

        section.ResetCommand.Execute(null);

        Assert.True(section.CanUndoReset);
        Assert.True(section.UndoResetCommand.CanExecute(null));

        _heard.Clear();
        section.UndoResetCommand.Execute(null);

        Assert.Equal(["dekon", "funk", "stoppuhr"], section.Ids);
        Assert.Equal("dekon,funk,stoppuhr", _settings.Get(HelperOrderSection.SettingsKey));
        Assert.Equal(["dekon", "funk", "stoppuhr"], Assert.Single(_heard));
        Assert.False(section.CanUndoReset);
        Assert.Equal(HelperOrderSection.UndoneText, reader.Said[^1]);
        Assert.False(section.MoveUpCommand.CanExecute(section.Rows[0]));
        Assert.True(section.MoveUpCommand.CanExecute(section.Rows[2]));
    }

    [Fact]
    public void A_move_after_the_reset_ends_the_offer()
    {
        var section = Section();
        section.Move(2, 0);
        section.ResetCommand.Execute(null);

        section.Move(0, 1);

        Assert.False(section.CanUndoReset);
        section.UndoResetCommand.Execute(null);
        Assert.Equal(["funk", "stoppuhr", "dekon"], section.Ids);
    }

    [Fact]
    public void A_reset_of_the_shipped_order_offers_nothing_and_leaves_an_earlier_offer_standing()
    {
        var section = Section();
        section.ResetCommand.Execute(null);
        Assert.False(section.CanUndoReset);
        section.Move(2, 0);
        section.ResetCommand.Execute(null);

        section.ResetCommand.Execute(null);

        Assert.True(section.CanUndoReset);
        section.UndoResetCommand.Execute(null);
        Assert.Equal(["dekon", "stoppuhr", "funk"], section.Ids);
    }

    [Fact]
    public void A_reset_is_not_taken_back_while_a_row_is_dragged()
    {
        var section = Section();
        section.Move(2, 0);
        section.ResetCommand.Execute(null);
        var raised = 0;
        section.UndoResetCommand.CanExecuteChanged += (_, _) => raised++;

        section.IsDragging = true;

        Assert.Equal(1, raised);
        Assert.False(section.UndoResetCommand.CanExecute(null));
        section.UndoResetCommand.Execute(null);
        Assert.Equal(["stoppuhr", "funk", "dekon"], section.Ids);

        section.IsDragging = false;
        section.UndoResetCommand.Execute(null);

        Assert.Equal(["dekon", "stoppuhr", "funk"], section.Ids);
    }
}
