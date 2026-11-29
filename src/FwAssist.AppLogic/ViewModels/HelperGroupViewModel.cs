using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>One category on the home screen: its heading, its tiles, and whether it is unfolded.</summary>
public sealed partial class HelperGroupViewModel : ObservableObject
{
    private readonly Action _foldChanged;

    internal HelperGroupViewModel(HelperCategory category, bool isExpanded, Action foldChanged)
    {
        Id = category.Id;
        Title = category.Title;
        _isExpanded = isExpanded;
        _foldChanged = foldChanged;
        Tiles = new(Items);
    }

    /// <summary>The category's id, <see cref="HelperCategory.Id"/>.</summary>
    public string Id { get; }

    public string Title { get; }

    public ReadOnlyObservableCollection<HelperTileViewModel> Tiles { get; }

    /// <summary>The tiles show. A folded group shows its heading only.</summary>
    [ObservableProperty]
    private bool _isExpanded;

    internal ObservableCollection<HelperTileViewModel> Items { get; } = [];

    partial void OnIsExpandedChanged(bool value) => _foldChanged();
}
