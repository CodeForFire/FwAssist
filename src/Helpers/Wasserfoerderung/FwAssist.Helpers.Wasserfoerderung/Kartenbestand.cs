using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Elevation;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>The installed Kartenpakete as both tabs use them: the map to draw, the heights and the ways.</summary>
public sealed class Kartenbestand
{
    private readonly IRegionPackLibrary? _maps;

    public Kartenbestand(IRegionPackLibrary? maps)
    {
        _maps = maps;
        Lade();
        if (maps is not null)
        {
            maps.InstalledChanged += (_, _) =>
            {
                Lade();
                Geaendert?.Invoke(this, EventArgs.Empty);
            };
        }
    }

    /// <summary>A pack, its road graph or its heights came or went.</summary>
    public event EventHandler? Geaendert;

    public IRegionPackLibrary? Bibliothek => _maps;

    public IReadOnlyList<InstalledRegionPack> Pakete { get; private set; } = [];

    /// <summary>Why the packs could not be read, in German; null when they could.</summary>
    public string? Fehler { get; private set; }

    public ElevationSet Hoehen { get; private set; } = new([]);

    /// <summary>The pack is there but was installed without its heights.</summary>
    public bool FehlenHoehenBei(GeoPoint punkt) =>
        Pakete.Any(p => p.Info.Covers(punkt) && p.LacksHeights) && !Pakete.Any(p => p.Info.Covers(punkt) && !p.LacksHeights);

    private void Lade()
    {
        try
        {
            Pakete = _maps?.GetInstalled() ?? [];
            Fehler = null;
        }
        catch (RegionPackException e)
        {
            Pakete = [];
            Fehler = e.Message;
        }

        Hoehen = ElevationSet.Of(Pakete);
    }
}
