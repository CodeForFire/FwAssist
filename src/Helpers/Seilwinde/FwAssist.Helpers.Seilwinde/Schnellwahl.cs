using CommunityToolkit.Mvvm.ComponentModel;

namespace FwAssist.Helpers.Seilwinde;

/// <summary>
/// A filter chip that fills a field with a preset, such as PKW or MZ 16. It stays selected, with its
/// check mark, as long as the field holds the preset's value, typed or tapped; another value clears
/// it. Tapping a chip that is already selected changes nothing.
/// </summary>
public sealed partial class Schnellwahl : ObservableObject
{
    private readonly Action<Schnellwahl> _selected;

    internal Schnellwahl(Voreinstellung vorgabe, Action<Schnellwahl> selected)
    {
        Vorgabe = vorgabe;
        _selected = selected;
    }

    public Voreinstellung Vorgabe { get; }

    public string Label => Vorgabe.Label;

    public string Untertitel => Vorgabe.Untertitel;

    public bool HasUntertitel => Untertitel.Length > 0;

    /// <summary>What a screen reader says: "PKW, 1,5 t".</summary>
    public string Name => Vorgabe.Name;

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
