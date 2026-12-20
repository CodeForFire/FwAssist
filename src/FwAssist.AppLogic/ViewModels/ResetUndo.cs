using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// RÜCKGÄNGIG after a Rechner's ZURÜCKSETZEN: the values that were in the fields, kept until the
/// user types the next one. A glove on the wrong button otherwise costs every number on the page
/// (#129).
/// </summary>
public sealed partial class ResetUndo : ObservableObject
{
    /// <summary>What a screen reader hears after a reset that can be taken back.</summary>
    public const string ResetText = "Zurückgesetzt. Rückgängig ist möglich.";

    /// <summary>What a screen reader hears once the values are back.</summary>
    public const string UndoneText = "Eingaben wiederhergestellt.";

    private readonly IScreenReader? _screenReader;
    private IReadOnlyList<(NumberField Field, string Text)> _before = [];
    private bool _busy;

    public ResetUndo(IScreenReader? screenReader = null) => _screenReader = screenReader;

    /// <summary>Whether a reset can be taken back.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UndoCommand))]
    private bool _canUndo;

    /// <summary>
    /// Runs <paramref name="reset"/> and keeps what it changed in <paramref name="fields"/>. A reset
    /// that changes nothing leaves an earlier offer standing.
    /// </summary>
    public void Reset(IReadOnlyList<NumberField> fields, Action reset)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(reset);
        var texts = fields.Select(f => (Field: f, f.Text)).ToList();
        Quietly(() => NumberField.InOneWrite(fields, reset));
        var changed = texts.Where(t => !string.Equals(t.Field.Text, t.Text, StringComparison.Ordinal)).ToList();
        if (changed.Count == 0)
        {
            return;
        }

        _before = changed;
        CanUndo = true;
        _screenReader?.Announce(ResetText);
    }

    /// <summary>An input changed. Typed by the user, it ends the offer: the old values no longer fit.</summary>
    public void Touched()
    {
        if (!_busy)
        {
            Forget();
        }
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        var before = _before;
        Forget();
        Quietly(() => NumberField.InOneWrite([.. before.Select(b => b.Field)], () =>
        {
            foreach (var (field, text) in before)
            {
                field.Text = text;
            }
        }));
        _screenReader?.Announce(UndoneText);
    }

    private void Forget()
    {
        _before = [];
        CanUndo = false;
    }

    // The fields report every change, and those made here are not the user's.
    private void Quietly(Action change)
    {
        _busy = true;
        try
        {
            change();
        }
        finally
        {
            _busy = false;
        }
    }
}
