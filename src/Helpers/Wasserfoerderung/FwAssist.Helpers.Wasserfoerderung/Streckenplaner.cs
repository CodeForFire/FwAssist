using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// Lays a Schlauchstrecke along streets and paths, offline on a pack's road graph. It takes the way
/// on foot: a hose may lie on a footpath and against a one-way street.
/// </summary>
public sealed class Streckenplaner(Kartenbestand bestand)
{
    /// <summary>Two points further apart than this are no Schlauchstrecke, and their ways too many to read.</summary>
    public const double HoechstensMetres = 15_000;

    /// <summary>A pump further than this from every way a vehicle may use cannot be reached by one.</summary>
    public const double ZufahrtMetres = 25;

    /// <summary>The way may leave the box around its ends by this much.</summary>
    private const double RandMetres = 1000;

    public const string OhnePaketText = "Für diese Punkte ist kein Kartenpaket geladen. Beide müssen im selben Paket liegen.";

    public const string OhneStrassennetzText = "Ohne Straßennetz geht keine Strecke. Unter Einstellungen → Kartenpakete STRASSENNETZ LADEN.";

    public const string ZuWeitText = "Die Punkte liegen mehr als 15 km auseinander. Zu weit für eine Schlauchstrecke.";

    public const string KeinWegText = "Kein Weg gefunden. Punkte näher an eine Straße oder einen Weg setzen.";

    private readonly Kartenbestand _bestand = bestand ?? throw new ArgumentNullException(nameof(bestand));

    /// <summary>The Schlauchstrecke through <paramref name="punkte"/> in their order, with its heights.</summary>
    /// <exception cref="RegionPackException">There is none; the message says why, in German.</exception>
    public async Task<Strecke> PlaneAsync(IReadOnlyList<GeoPoint> punkte, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(punkte);
        List<GeoPoint> linie = [punkte[0]];
        for (var i = 1; i < punkte.Count; i++)
        {
            linie.AddRange(await WegAsync(punkte[i - 1], punkte[i], cancellationToken));
        }

        var hoehen = _bestand.Hoehen;
        return await Task.Run(() => Strecke.Entlang(linie, hoehen.HeightAt), cancellationToken);
    }

    /// <summary>
    /// Whether a way a vehicle may use passes <paramref name="punkt"/>. Where that cannot be told, it
    /// is taken to: the hint is for what is known not to be reachable.
    /// </summary>
    public async Task<bool> IstErreichbarAsync(GeoPoint punkt)
    {
        ArgumentNullException.ThrowIfNull(punkt);
        if (_bestand.Bibliothek is not { } maps || Paket(punkt, punkt) is not { HasRoads: true } paket)
        {
            return true;
        }

        try
        {
            var wege = await maps.GetRoadsAsync(paket, GeoBox.Around(punkt, 2 * ZufahrtMetres), Fortbewegung.Fahrzeug);
            return Router.MetresToWay(wege, punkt, Fortbewegung.Fahrzeug) <= ZufahrtMetres;
        }
        catch (RegionPackException)
        {
            // The route itself was read from the same file; a failure now only costs this hint.
            return true;
        }
    }

    // The points after `von` up to and including `bis`.
    private async Task<IEnumerable<GeoPoint>> WegAsync(GeoPoint von, GeoPoint bis, CancellationToken cancellationToken)
    {
        if (_bestand.Bibliothek is not { } maps || Paket(von, bis) is not { } paket)
        {
            throw new RegionPackException(OhnePaketText);
        }

        if (!paket.HasRoads)
        {
            throw new RegionPackException(OhneStrassennetzText);
        }

        if (GeoMath.Metres(von, bis) > HoechstensMetres)
        {
            throw new RegionPackException(ZuWeitText);
        }

        var wege = await maps.GetRoadsAsync(paket, GeoBox.Spanning(von, bis, RandMetres), Fortbewegung.ZuFuss, cancellationToken);
        var route = await Task.Run(() => Router.Find(wege, von, bis, Fortbewegung.ZuFuss), cancellationToken)
            ?? throw new RegionPackException(KeinWegText);
        return route.Points.Skip(1).Append(bis).Where((p, i) => i > 0 || !p.Equals(von));
    }

    // One with a road graph first: near a border two packs can hold both points.
    private InstalledRegionPack? Paket(GeoPoint von, GeoPoint bis) =>
        _bestand.Pakete.Where(p => p.Info.Covers(von) && p.Info.Covers(bis)).OrderByDescending(p => p.HasRoads).FirstOrDefault();
}
