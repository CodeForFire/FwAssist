using System.Collections.ObjectModel;
using FwAssist.AppLogic.Helpers;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// One Bereich in Einstellungen' order, as the overview shows it: its helpers stay together, and it
/// moves as a whole (#257).
/// </summary>
public sealed class HelperOrderGroup
{
    internal HelperOrderGroup(HelperCategory category)
    {
        Id = category.Id;
        Title = category.Title;
        Rows = new(Items);
    }

    /// <summary>The category's id, <see cref="HelperCategory.Id"/>.</summary>
    public string Id { get; }

    public string Title { get; }

    /// <summary>The Bereich's helpers, in the order chosen.</summary>
    public ReadOnlyObservableCollection<HelperOrderRow> Rows { get; }

    /// <summary>What a screen reader says for the grip that drags the whole Bereich.</summary>
    public string DragName => $"Bereich {Title} verschieben";

    /// <summary>What a screen reader says for the arrow that moves the Bereich one place up.</summary>
    public string UpName => $"Bereich {Title} nach oben";

    /// <summary>What a screen reader says for the arrow that moves the Bereich one place down.</summary>
    public string DownName => $"Bereich {Title} nach unten";

    internal ObservableCollection<HelperOrderRow> Items { get; } = [];
}
