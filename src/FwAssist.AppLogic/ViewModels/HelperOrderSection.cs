using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Core;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// The order of the helpers on the overview, changed in Einstellungen. It is kept in
/// <see cref="IHelperSettings"/> as the helpers' ids, so it survives a process death and an update.
/// </summary>
public sealed partial class HelperOrderSection : ObservableObject
{
    /// <summary>
    /// The settings key. It belongs to the shell, not a helper, so it starts with <c>shell</c>,
    /// which no helper id is.
    /// </summary>
    public const string SettingsKey = "shell.order";

    /// <summary>What a screen reader hears once RÜCKGÄNGIG brought the order back.</summary>
    public const string UndoneText = "Reihenfolge wiederhergestellt.";

    private readonly IReadOnlyList<IHelperModule> _defaults;
    private readonly IHelperSettings _settings;
    private readonly Action<IReadOnlyList<string>> _changed;
    private readonly IScreenReader? _screenReader;
    private readonly ObservableCollection<HelperOrderRow> _rows;
    private IReadOnlyList<string>? _beforeReset;

    /// <param name="modules">Every helper, in the default order.</param>
    /// <param name="settings">Where the order is kept.</param>
    /// <param name="changed">Hears the new order, as ids, after every change.</param>
    /// <param name="screenReader">Is told where a helper went after an arrow moved it; null says nothing.</param>
    public HelperOrderSection(
        IReadOnlyList<IHelperModule> modules,
        IHelperSettings settings,
        Action<IReadOnlyList<string>> changed,
        IScreenReader? screenReader = null)
    {
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(changed);
        _defaults = modules;
        _settings = settings;
        _changed = changed;
        _screenReader = screenReader;
        _rows = new(Arrange(modules, settings.Get(SettingsKey)).Select(m => new HelperOrderRow(m.Id, m.Title)));
        Rows = new(_rows);
    }

    public ReadOnlyObservableCollection<HelperOrderRow> Rows { get; }

    /// <summary>
    /// A row is being dragged. The drag remembers rows by their places, so a reset in the middle of
    /// it would make the drop move another helper: reset waits until the finger lets go.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    [NotifyCanExecuteChangedFor(nameof(UndoResetCommand))]
    private bool _isDragging;

    /// <summary>Whether REIHENFOLGE ZURÜCKSETZEN can be taken back: until the next move.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UndoResetCommand))]
    private bool _canUndoReset;

    /// <summary>The helpers' ids, in the order the user chose.</summary>
    public IReadOnlyList<string> Ids => _rows.Select(r => r.Id).ToList();

    /// <summary>
    /// The modules in the stored order. A stored id no module claims any more is skipped, and a
    /// module the stored order does not know yet, one new in an update, goes at the end.
    /// </summary>
    public static IReadOnlyList<IHelperModule> Arrange(IReadOnlyList<IHelperModule> modules, string? stored)
    {
        ArgumentNullException.ThrowIfNull(modules);
        if (string.IsNullOrEmpty(stored))
        {
            return modules;
        }

        var byId = modules.ToDictionary(m => m.Id, StringComparer.Ordinal);

        // Each id takes its helper out of byId, so a repeated id finds nothing the second time.
        var arranged = stored.Split(',')
            .Select(id => byId.Remove(id, out var module) ? module : null)
            .OfType<IHelperModule>()
            .ToList();
        arranged.AddRange(modules.Where(m => byId.ContainsKey(m.Id)));
        return arranged;
    }

    private bool CanReset => !IsDragging;

    /// <summary>Back to the order the app ships with. Stores nothing, so a later new helper keeps its own place.</summary>
    [RelayCommand(CanExecute = nameof(CanReset))]
    private void Reset()
    {
        if (IsDragging)
        {
            return;
        }

        var before = Ids;
        Place(_defaults.Select(m => m.Id).ToList());
        _settings.Set(SettingsKey, string.Empty);

        // A reset of the shipped order leaves an earlier offer standing.
        if (!before.SequenceEqual(Ids, StringComparer.Ordinal))
        {
            _beforeReset = before;
            CanUndoReset = true;
        }

        Changed();
    }

    private bool CanUndo() => CanUndoReset && !IsDragging;

    /// <summary>RÜCKGÄNGIG: the order from before the reset, which took many taps to build (#129).</summary>
    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void UndoReset()
    {
        if (_beforeReset is not { } before || IsDragging)
        {
            return;
        }

        ForgetReset();
        Place(before);
        _settings.Set(SettingsKey, string.Join(',', Ids));
        Changed();
        _screenReader?.Announce(UndoneText);
    }

    private void ForgetReset()
    {
        _beforeReset = null;
        CanUndoReset = false;
    }

    private void Place(IReadOnlyList<string> ids)
    {
        for (var i = 0; i < ids.Count; i++)
        {
            var from = IndexOf(ids[i]);
            if (from != i)
            {
                _rows.Move(from, i);
            }
        }
    }

    /// <summary>
    /// Moves the helper at <paramref name="from"/> to <paramref name="to"/>, where the user dropped
    /// it. A place outside the list, or the same place, changes nothing.
    /// </summary>
    public void Move(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= _rows.Count || to >= _rows.Count)
        {
            return;
        }

        ForgetReset();
        _rows.Move(from, to);
        _settings.Set(SettingsKey, string.Join(',', Ids));
        Changed();
    }

    private bool CanMoveUp(HelperOrderRow? row) => !IsDragging && row is not null && IndexOf(row.Id) > 0;

    /// <summary>
    /// One place up, by the arrow in the row: dragging needs a finger that can hold and pull, and
    /// a screen reader or a switch has none (#129).
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp(HelperOrderRow? row) => Step(row, -1);

    private bool CanMoveDown(HelperOrderRow? row) =>
        !IsDragging && row is not null && IndexOf(row.Id) is >= 0 and var index && index < _rows.Count - 1;

    /// <summary>One place down, by the arrow in the row.</summary>
    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown(HelperOrderRow? row) => Step(row, 1);

    // The row moves away from under the finger, so a screen reader is told where it went.
    private void Step(HelperOrderRow? row, int by)
    {
        if (row is null || IsDragging)
        {
            return;
        }

        var from = IndexOf(row.Id);
        var to = from + by;
        if (from < 0 || to < 0 || to >= _rows.Count)
        {
            return;
        }

        Move(from, to);
        _screenReader?.Announce($"{row.Title}, Platz {Formatting.Number(to + 1)} von {Formatting.Number(_rows.Count)}");
    }

    /// <summary>
    /// Where a row picked up at <paramref name="from"/> lands after the finger moved it by
    /// <paramref name="offset"/>: one place per row height passed, rounded to the nearest, never
    /// outside the list of <paramref name="count"/> rows. A row of no height stays put.
    /// </summary>
    public static int DropPlace(int from, double offset, double rowHeight, int count)
    {
        if (count <= 0 || rowHeight <= 0 || double.IsNaN(offset))
        {
            return from;
        }

        var places = Math.Round(Math.Clamp(offset / rowHeight, -count, count), MidpointRounding.AwayFromZero);
        return Math.Clamp(from + (int)places, 0, count - 1);
    }

    // The first row cannot go up and the last cannot go down, and which rows those are just changed.
    private void Changed()
    {
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
        _changed(Ids);
    }

    private int IndexOf(string id)
    {
        for (var i = 0; i < _rows.Count; i++)
        {
            if (string.Equals(_rows[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
