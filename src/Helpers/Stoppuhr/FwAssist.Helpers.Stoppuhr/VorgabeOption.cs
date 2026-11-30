using CommunityToolkit.Mvvm.ComponentModel;

namespace FwAssist.Helpers.Stoppuhr;

/// <summary>One button of the Vorgabe selector. Checking it tells the Stoppuhr which times apply.</summary>
public sealed partial class VorgabeOption : ObservableObject
{
    private readonly Action<VorgabeOption> _selected;

    internal VorgabeOption(string id, string label, string name, Action<VorgabeOption> selected)
    {
        Id = id;
        Label = label;
        Name = name;
        _selected = selected;
    }

    public string Id { get; }

    /// <summary>The button's text, upper case.</summary>
    public string Label { get; }

    /// <summary>What a screen reader says: the label alone, "THL A", says too little.</summary>
    public string Name { get; }

    [ObservableProperty]
    private bool _isSelected;

    partial void OnIsSelectedChanged(bool value)
    {
        if (value)
        {
            _selected(this);
        }
    }
}
