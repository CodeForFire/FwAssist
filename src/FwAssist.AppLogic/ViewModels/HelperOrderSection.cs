using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Core;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// The order of the helpers on the overview, changed in Einstellungen. It shows the Bereiche the
/// overview shows, in the same order: a Bereich moves as a whole, and a helper moves inside its
/// Bereich (#257). The order is kept in <see cref="IHelperSettings"/> as the helpers' ids, so it
/// survives a process death and an update.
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
    private readonly ObservableCollection<HelperOrderGroup> _groups = [];
    private IReadOnlyList<string>? _beforeReset;

    /// <param name="modules">Every helper, in the default order.</param>
    /// <param name="settings">Where the order is kept.</param>
    /// <param name="changed">Hears the new order, as ids, after every change.</param>
    /// <param name="screenReader">Is told where a helper or Bereich went after an arrow moved it; null says nothing.</param>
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
        foreach (var module in Arrange(modules, settings.Get(SettingsKey)))
        {
            var group = _groups.FirstOrDefault(g => string.Equals(g.Id, module.Category.Id, StringComparison.Ordinal));
            if (group is null)
            {
                group = new HelperOrderGroup(module.Category);
                _groups.Add(group);
            }

            group.Items.Add(new HelperOrderRow(module.Id, module.Title));
        }

        Groups = new(_groups);
    }

    /// <summary>The Bereiche, in the order the overview shows them, each with its helpers.</summary>
    public ReadOnlyObservableCollection<HelperOrderGroup> Groups { get; }

    /// <summary>
    /// A row or a Bereich is being dragged. The drag remembers them by their places, so a reset in
    /// the middle of it would make the drop move another one: reset waits until the finger lets go.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveGroupUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveGroupDownCommand))]
    [NotifyCanExecuteChangedFor(nameof(UndoResetCommand))]
    private bool _isDragging;

    /// <summary>Whether REIHENFOLGE ZURÜCKSETZEN can be taken back: until the next move.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UndoResetCommand))]
    private bool _canUndoReset;

    /// <summary>The helpers' ids, in the order the user chose, a Bereich's helpers together.</summary>
    public IReadOnlyList<string> Ids => _groups.SelectMany(g => g.Items).Select(r => r.Id).ToList();

    /// <summary>
    /// The modules in the stored order, a Bereich's helpers together where its first one stands, as
    /// the overview shows them. A stored id no module claims any more is skipped, and a module the
    /// stored order does not know yet, one new in an update, goes at the end of its Bereich.
    /// </summary>
    public static IReadOnlyList<IHelperModule> Arrange(IReadOnlyList<IHelperModule> modules, string? stored)
    {
        ArgumentNullException.ThrowIfNull(modules);
        var byId = modules.ToDictionary(m => m.Id, StringComparer.Ordinal);

        // Each id takes its helper out of byId, so a repeated id finds nothing the second time.
        var arranged = (stored ?? string.Empty).Split(',')
            .Select(id => byId.Remove(id, out var module) ? module : null)
            .OfType<IHelperModule>()
            .ToList();
        arranged.AddRange(modules.Where(m => byId.ContainsKey(m.Id)));
        return arranged.GroupBy(m => m.Category.Id, StringComparer.Ordinal).SelectMany(g => g).ToList();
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
        Place(Arrange(_defaults, null).Select(m => m.Id).ToList());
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
        Store();
        _screenReader?.Announce(UndoneText);
    }

    private void ForgetReset()
    {
        _beforeReset = null;
        CanUndoReset = false;
    }

    // The ids come from this section, so each names a row it holds, and a Bereich's rows stand together.
    private void Place(IReadOnlyList<string> ids)
    {
        var rows = ids
            .Select(id => _groups.SelectMany(g => g.Items.Select(r => (Group: g, Row: r)))
                .First(p => string.Equals(p.Row.Id, id, StringComparison.Ordinal)))
            .ToList();
        OrderedMoves.Reorder(_groups, rows.Select(p => p.Group).Distinct().ToList());
        foreach (var group in _groups)
        {
            OrderedMoves.Reorder(group.Items, rows.Where(p => ReferenceEquals(p.Group, group)).Select(p => p.Row).ToList());
        }
    }

    /// <summary>
    /// Moves the Bereich at <paramref name="from"/> to <paramref name="to"/>, where the user dropped
    /// it, its helpers with it. A place outside the list, or the same place, changes nothing.
    /// </summary>
    public void MoveGroup(int from, int to)
    {
        if (!IsMove(from, to, _groups.Count))
        {
            return;
        }

        ForgetReset();
        _groups.Move(from, to);
        Store();
    }

    /// <summary>
    /// Moves the helper at <paramref name="from"/> in <paramref name="group"/> to <paramref name="to"/>,
    /// where the user dropped it. A helper stays in its Bereich. A place outside the Bereich, the same
    /// place, or a Bereich this section does not hold, changes nothing.
    /// </summary>
    public void Move(HelperOrderGroup group, int from, int to)
    {
        ArgumentNullException.ThrowIfNull(group);
        if (!_groups.Contains(group) || !IsMove(from, to, group.Items.Count))
        {
            return;
        }

        ForgetReset();
        group.Items.Move(from, to);
        Store();
    }

    private static bool IsMove(int from, int to, int count) =>
        from != to && from >= 0 && to >= 0 && from < count && to < count;

    private bool CanMoveUp(HelperOrderRow? row) => !IsDragging && PlaceOf(row) is { Index: > 0 };

    /// <summary>
    /// One place up inside its Bereich, by the arrow in the row: dragging needs a finger that can
    /// hold and pull, and a screen reader or a switch has none (#129).
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp(HelperOrderRow? row) => Step(row, -1);

    private bool CanMoveDown(HelperOrderRow? row) =>
        !IsDragging && PlaceOf(row) is { } place && place.Index < place.Group.Items.Count - 1;

    /// <summary>One place down inside its Bereich, by the arrow in the row.</summary>
    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown(HelperOrderRow? row) => Step(row, 1);

    private bool CanMoveGroupUp(HelperOrderGroup? group) => !IsDragging && group is not null && _groups.IndexOf(group) > 0;

    /// <summary>The Bereich one place up, with its helpers, by the arrow in its heading.</summary>
    [RelayCommand(CanExecute = nameof(CanMoveGroupUp))]
    private void MoveGroupUp(HelperOrderGroup? group) => StepGroup(group, -1);

    private bool CanMoveGroupDown(HelperOrderGroup? group) =>
        !IsDragging && group is not null && _groups.IndexOf(group) is >= 0 and var index && index < _groups.Count - 1;

    /// <summary>The Bereich one place down, with its helpers, by the arrow in its heading.</summary>
    [RelayCommand(CanExecute = nameof(CanMoveGroupDown))]
    private void MoveGroupDown(HelperOrderGroup? group) => StepGroup(group, 1);

    // The row moves away from under the finger, so a screen reader is told where it went.
    private void Step(HelperOrderRow? row, int by)
    {
        if (row is null || IsDragging || PlaceOf(row) is not { } place)
        {
            return;
        }

        var to = place.Index + by;
        if (to < 0 || to >= place.Group.Items.Count)
        {
            return;
        }

        Move(place.Group, place.Index, to);
        _screenReader?.Announce($"{row.Title}, Platz {Formatting.Number(to + 1)} von {Formatting.Number(place.Group.Items.Count)}");
    }

    private void StepGroup(HelperOrderGroup? group, int by)
    {
        if (IsDragging || group is null)
        {
            return;
        }

        var from = _groups.IndexOf(group);
        var to = from + by;
        if (from < 0 || to < 0 || to >= _groups.Count)
        {
            return;
        }

        MoveGroup(from, to);
        _screenReader?.Announce($"Bereich {group.Title}, Platz {Formatting.Number(to + 1)} von {Formatting.Number(_groups.Count)}");
    }

    /// <summary>
    /// Where an item picked up at <paramref name="from"/> lands after the finger moved it by
    /// <paramref name="offset"/>, among items of the given <paramref name="heights"/>, which differ
    /// for Bereiche of more and fewer helpers. It passes an item once it has moved over half of it,
    /// and never leaves the list. An item of no height stays put.
    /// </summary>
    public static int DropPlace(int from, double offset, IReadOnlyList<double> heights)
    {
        ArgumentNullException.ThrowIfNull(heights);
        if (from < 0 || from >= heights.Count || heights[from] <= 0 || double.IsNaN(offset))
        {
            return from;
        }

        var to = from;
        var passed = 0.0;
        if (offset > 0)
        {
            while (to + 1 < heights.Count && offset >= passed + (heights[to + 1] / 2))
            {
                passed += heights[to + 1];
                to++;
            }
        }
        else
        {
            while (to > 0 && -offset >= passed + (heights[to - 1] / 2))
            {
                passed += heights[to - 1];
                to--;
            }
        }

        return to;
    }

    private void Store()
    {
        _settings.Set(SettingsKey, string.Join(',', Ids));
        Changed();
    }

    // The first row cannot go up and the last cannot go down, and which rows those are just changed.
    private void Changed()
    {
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
        MoveGroupUpCommand.NotifyCanExecuteChanged();
        MoveGroupDownCommand.NotifyCanExecuteChanged();
        _changed(Ids);
    }

    private (HelperOrderGroup Group, int Index)? PlaceOf(HelperOrderRow? row)
    {
        if (row is null)
        {
            return null;
        }

        foreach (var group in _groups)
        {
            for (var i = 0; i < group.Items.Count; i++)
            {
                if (string.Equals(group.Items[i].Id, row.Id, StringComparison.Ordinal))
                {
                    return (group, i);
                }
            }
        }

        return null;
    }
}
