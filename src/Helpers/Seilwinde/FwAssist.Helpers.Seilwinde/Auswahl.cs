using CommunityToolkit.Mvvm.ComponentModel;

namespace FwAssist.Helpers.Seilwinde;

/// <summary>
/// One button of a choice, such as the Untergrund. Checking it tells the view model which value
/// applies; a RadioButton writes false when another one is chosen, and that changes nothing.
/// </summary>
public sealed partial class Auswahl : ObservableObject
{
    private readonly Action<Auswahl> _selected;

    internal Auswahl(Enum wert, string label, string untertitel, string name, Action<Auswahl> selected)
    {
        Wert = wert;
        Label = label;
        Untertitel = untertitel;
        Name = name;
        _selected = selected;
    }

    /// <summary>The value the button stands for.</summary>
    public Enum Wert { get; }

    /// <summary>The button's text, upper case.</summary>
    public string Label { get; }

    /// <summary>A second, smaller line, or empty.</summary>
    public string Untertitel { get; }

    public bool HasUntertitel => Untertitel.Length > 0;

    /// <summary>What a screen reader says: "SCHLAMM" alone says too little.</summary>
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
