using FwAssist.AppLogic.Services.Location;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// The phone's one position source, shared by the two tabs: it runs while at least one of them
/// needs it, so MEIN STANDORT on one never ends the recording on the other.
/// </summary>
public sealed class Standortquelle
{
    private readonly ILocationSource? _quelle;
    private readonly HashSet<object> _nutzer = new(ReferenceEqualityComparer.Instance);

    public Standortquelle(ILocationSource? quelle)
    {
        _quelle = quelle;
        if (quelle is not null)
        {
            quelle.FixChanged += (_, e) => Fix?.Invoke(this, e);
        }
    }

    public event EventHandler<GeoFixEventArgs>? Fix;

    public bool IsVerfuegbar => _quelle is not null;

    public bool IsUngefaehr => _quelle is { IsApproximate: true };

    public bool BrauchtErklaerung => _quelle is { NeedsExplanation: true };

    /// <summary>
    /// <paramref name="nutzer"/> needs fixes from now. One that gave up while Android's dialog was
    /// open gets none, and the source stays off if nobody else needs it.
    /// </summary>
    public async Task<LocationAccess> StarteAsync(object nutzer)
    {
        if (_quelle is null)
        {
            return LocationAccess.SwitchedOff;
        }

        _nutzer.Add(nutzer);
        var zugang = await _quelle.StartAsync();
        if (zugang != LocationAccess.Granted)
        {
            _nutzer.Remove(nutzer);
        }
        else if (_nutzer.Count == 0)
        {
            _quelle.Stop();
        }

        return zugang;
    }

    /// <summary><paramref name="nutzer"/> needs no more fixes.</summary>
    public void Beende(object nutzer)
    {
        if (_nutzer.Remove(nutzer) && _nutzer.Count == 0)
        {
            _quelle?.Stop();
        }
    }
}
