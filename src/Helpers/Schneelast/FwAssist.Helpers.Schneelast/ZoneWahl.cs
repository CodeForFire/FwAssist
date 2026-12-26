using CommunityToolkit.Mvvm.ComponentModel;

namespace FwAssist.Helpers.Schneelast;

/// <summary>One Schneelastzone to choose on the ZONE tab.</summary>
public sealed partial class ZoneWahl : ObservableObject
{
    private readonly Action<Schneelastzone> _chosen;

    /// <param name="zone">The zone.</param>
    /// <param name="isChosen">Whether it was chosen before.</param>
    /// <param name="chosen">Called when the user chooses it.</param>
    public ZoneWahl(Schneelastzone zone, bool isChosen, Action<Schneelastzone> chosen)
    {
        ArgumentNullException.ThrowIfNull(zone);
        ArgumentNullException.ThrowIfNull(chosen);
        Zone = zone;
        _isChosen = isChosen;
        _chosen = chosen;
    }

    public Schneelastzone Zone { get; }

    /// <summary>What a screen reader says: "Zone 2a".</summary>
    public string Name => $"Zone {Zone.Name}";

    [ObservableProperty]
    private bool _isChosen;

    partial void OnIsChosenChanged(bool value)
    {
        if (value)
        {
            _chosen(Zone);
        }
    }
}
