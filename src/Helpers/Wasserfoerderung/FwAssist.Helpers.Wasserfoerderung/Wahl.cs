using CommunityToolkit.Mvvm.ComponentModel;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// One button of a choice, such as the Schlauch. Checking it tells the view model; a RadioButton
/// writes false when another one is chosen, and that changes nothing.
/// </summary>
public sealed partial class Wahl : ObservableObject
{
    private readonly Action _gewaehlt;

    internal Wahl(int wert, string label, string untertitel, string name, bool isSelected, Action gewaehlt)
    {
        Wert = wert;
        Label = label;
        Untertitel = untertitel;
        Name = name;
        _isSelected = isSelected;
        _gewaehlt = gewaehlt;
    }

    /// <summary>The value the button stands for: l/min, bar, a number of lines or a <see cref="Schlauchart"/>.</summary>
    public int Wert { get; }

    public string Label { get; }

    /// <summary>A second, smaller line, or empty.</summary>
    public string Untertitel { get; }

    public bool HasUntertitel => Untertitel.Length > 0;

    /// <summary>What a screen reader says: "2" alone says too little.</summary>
    public string Name { get; }

    [ObservableProperty]
    private bool _isSelected;

    partial void OnIsSelectedChanged(bool value)
    {
        if (value)
        {
            _gewaehlt();
        }
    }
}
