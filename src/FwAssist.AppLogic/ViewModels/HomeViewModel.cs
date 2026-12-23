using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// The helpers, one tile each, grouped by <see cref="HelperCategory"/>. The order chosen in
/// Einstellungen decides both: a group stands where its first helper stands, and inside a group
/// the helpers keep that order. Which groups are folded is kept in <see cref="IHelperSettings"/>.
/// </summary>
public sealed partial class HomeViewModel : ObservableObject
{
    /// <summary>
    /// The settings key for the folded groups, their category ids joined by commas. It belongs to
    /// the shell, so it starts with <c>shell</c>, which no helper id is.
    /// </summary>
    public const string FoldedKey = "shell.folded";

    private readonly IHelperSettings _settings;
    private readonly Action _openSettings;
    private readonly Action _openAbout;
    private readonly Action? _openMapPacks;
    private readonly ObservableCollection<HelperGroupViewModel> _groups = [];
    private readonly List<HelperTileViewModel> _tiles = [];
    private readonly Dictionary<HelperTileViewModel, HelperGroupViewModel> _groupOf = [];

    public HomeViewModel(
        IReadOnlyList<IHelperModule> modules,
        IHelperSettings settings,
        Action<string> open,
        Action openSettings,
        Action openAbout,
        MapPacksSection? maps = null,
        Action? openMapPacks = null)
    {
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(openSettings);
        ArgumentNullException.ThrowIfNull(openAbout);

        _settings = settings;
        _openSettings = openSettings;
        _openAbout = openAbout;
        _openMapPacks = openMapPacks;
        Maps = maps;
        var folded = (settings.Get(FoldedKey) ?? string.Empty).Split(',').ToHashSet(StringComparer.Ordinal);
        foreach (var module in modules)
        {
            var group = _groups.FirstOrDefault(g => string.Equals(g.Id, module.Category.Id, StringComparison.Ordinal));
            if (group is null)
            {
                group = new HelperGroupViewModel(module.Category, !folded.Contains(module.Category.Id), StoreFolded);
                _groups.Add(group);
            }

            var tile = new HelperTileViewModel(module, open);
            group.Items.Add(tile);
            _tiles.Add(tile);
            _groupOf.Add(tile, group);
        }

        Groups = new(_groups);
    }

    public ReadOnlyObservableCollection<HelperGroupViewModel> Groups { get; }

    /// <summary>The Kartenpakete, for the hint that one has new data, or null where the platform offers none.</summary>
    public MapPacksSection? Maps { get; }

    /// <summary>
    /// How far down the list is scrolled. The view is built anew on every return to the overview
    /// and reads its place from here (#152). Not persisted: after a process death the list starts
    /// at the top.
    /// </summary>
    public double ScrollOffset { get; set; }

    /// <summary>
    /// Puts the tiles in the given order of helper ids, and the groups where their first tile now
    /// stands. A tile whose id is not given keeps its place after the others. A group stays folded
    /// or unfolded.
    /// </summary>
    public void Arrange(IReadOnlyList<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var given = ids
            .Select(id => _tiles.Find(t => string.Equals(t.Id, id, StringComparison.Ordinal)))
            .OfType<HelperTileViewModel>()
            .Distinct()
            .ToList();
        var order = given.Concat(_tiles.Except(given)).ToList();
        _tiles.Clear();
        _tiles.AddRange(order);

        OrderedMoves.Reorder(_groups, order.Select(t => _groupOf[t]).Distinct().ToList());
        foreach (var group in _groups)
        {
            OrderedMoves.Reorder(group.Items, order.Where(t => ReferenceEquals(_groupOf[t], group)).ToList());
        }
    }

    [RelayCommand]
    private void OpenSettings() => _openSettings();

    [RelayCommand]
    private void OpenAbout() => _openAbout();

    [RelayCommand]
    private void OpenMapPacks() => _openMapPacks?.Invoke();

    private void StoreFolded() =>
        _settings.Set(FoldedKey, string.Join(',', _groups.Where(g => !g.IsExpanded).Select(g => g.Id)));
}
