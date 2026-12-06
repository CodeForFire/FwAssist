using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

// RÜCKGÄNGIG after a Rechner's ZURÜCKSETZEN (#129).
public class ResetUndoTests
{
    private readonly InMemoryHelperSettings _settings = new();
    private readonly FakeScreenReader _reader = new();
    private readonly ResetUndo _undo;
    private readonly NumberField _a;
    private readonly NumberField _b;

    public ResetUndoTests()
    {
        _undo = new ResetUndo(_reader);
        _a = Field("a");
        _b = Field("b");
    }

    private NumberField Field(string key) =>
        new(_settings, new NumberFieldRule(key, key, 0m, 100m, "Von 0 bis 100 möglich."), () => _undo.Touched());

    private void Clear() => _undo.Reset([_a, _b], () =>
    {
        _a.Text = string.Empty;
        _b.Text = string.Empty;
    });

    [Fact]
    public void Nothing_can_be_taken_back_before_a_reset()
    {
        _a.Text = "1";

        Assert.False(_undo.CanUndo);
        Assert.False(_undo.UndoCommand.CanExecute(null));
        _undo.UndoCommand.Execute(null);
        Assert.Equal("1", _a.Text);
    }

    [Fact]
    public void A_reset_can_be_taken_back_and_brings_every_value_back()
    {
        _a.Text = "1";
        _b.Text = "2";
        var raised = 0;
        _undo.UndoCommand.CanExecuteChanged += (_, _) => raised++;

        Clear();

        Assert.Equal(string.Empty, _a.Text);
        Assert.True(_undo.CanUndo);
        Assert.True(_undo.UndoCommand.CanExecute(null));
        Assert.Equal(1, raised);
        Assert.Equal([ResetUndo.ResetText], _reader.Said);

        _undo.UndoCommand.Execute(null);

        Assert.Equal("1", _a.Text);
        Assert.Equal("2", _b.Text);
        Assert.Equal("2", _settings.Get("b"));
        Assert.False(_undo.CanUndo);
        Assert.Equal([ResetUndo.ResetText, ResetUndo.UndoneText], _reader.Said);
    }

    [Fact]
    public void Only_what_the_reset_changed_is_brought_back()
    {
        _a.Text = "1";
        Clear();

        _undo.UndoCommand.Execute(null);

        Assert.Equal("1", _a.Text);
        Assert.Equal(string.Empty, _b.Text);
        Assert.Null(_settings.Get("b"));
    }

    [Fact]
    public void Typing_after_the_reset_ends_the_offer()
    {
        _a.Text = "1";
        Clear();

        _b.Text = "7";

        Assert.False(_undo.CanUndo);
        _undo.UndoCommand.Execute(null);
        Assert.Equal(string.Empty, _a.Text);
        Assert.Equal("7", _b.Text);
    }

    [Fact]
    public void A_reset_of_empty_fields_offers_nothing_and_says_nothing()
    {
        Clear();

        Assert.False(_undo.CanUndo);
        Assert.Empty(_reader.Said);
    }

    [Fact]
    public void A_second_reset_that_changes_nothing_leaves_the_offer_standing()
    {
        _a.Text = "1";
        Clear();

        Clear();

        Assert.True(_undo.CanUndo);
        _undo.UndoCommand.Execute(null);
        Assert.Equal("1", _a.Text);
    }

    [Fact]
    public void After_taking_back_typing_is_the_user_s_again()
    {
        _a.Text = "1";
        Clear();
        _undo.UndoCommand.Execute(null);

        _a.Text = "3";
        Clear();

        Assert.True(_undo.CanUndo);
        _undo.UndoCommand.Execute(null);
        Assert.Equal("3", _a.Text);
    }

    [Fact]
    public void A_reset_that_fails_still_listens_to_typing_afterwards()
    {
        _a.Text = "1";
        Clear();

        Assert.Throws<InvalidOperationException>(() => _undo.Reset([_a], () => throw new InvalidOperationException()));
        _a.Text = "5";

        Assert.False(_undo.CanUndo);
    }

    [Fact]
    public void It_works_without_a_screen_reader()
    {
        var undo = new ResetUndo();
        var field = new NumberField(_settings, new NumberFieldRule("c", "c", 0m, 100m, "x"), undo.Touched);
        field.Text = "4";

        undo.Reset([field], () => field.Text = string.Empty);
        undo.UndoCommand.Execute(null);

        Assert.Equal("4", field.Text);
    }
}
