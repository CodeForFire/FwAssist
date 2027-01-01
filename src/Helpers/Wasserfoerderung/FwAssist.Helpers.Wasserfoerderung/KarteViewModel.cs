using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services.Location;
using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>The map of one tab: the packs, the Schlauchstrecke with its marks, and where the phone is.</summary>
public sealed partial class KarteViewModel : ObservableObject
{
    /// <summary>Close enough to tell one street from the next.</summary>
    public const int NaheZoom = 17;

    // A circle no wider than the dot is not drawn; the same measure as the Hydrantenkarte's.
    private const double KreisMindestens = 18;

    private readonly Kartenbestand _bestand;
    private readonly Action<GeoPoint> _getippt;
    private readonly Func<Task>? _standort;

    // The map is being moved from here, not by the user's finger.
    private bool _bewegtSelbst;

    /// <param name="bestand">The installed packs.</param>
    /// <param name="getippt">What a tap on the map does.</param>
    /// <param name="standort">What MEIN STANDORT does; null offers no such button.</param>
    public KarteViewModel(Kartenbestand bestand, Action<GeoPoint> getippt, Func<Task>? standort)
    {
        ArgumentNullException.ThrowIfNull(bestand);
        _bestand = bestand;
        _getippt = getippt;
        _standort = standort;
        Map.ShowAll(bestand.Pakete, centerOnPacks: true);
        bestand.Geaendert += (_, _) =>
        {
            Map.ShowAll(bestand.Pakete, centerOnPacks: false);
            OnPropertyChanged(nameof(HasMap));
        };
        Map.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MapViewport.Zoom))
            {
                OnPropertyChanged(nameof(Standort));
            }
            else if (e.PropertyName == nameof(MapViewport.Center) && !_bewegtSelbst)
            {
                Folgt = false;
            }
        };
    }

    public MapViewport Map { get; } = new();

    public bool HasMap => _bestand.Pakete.Count > 0;

    public bool HasStandort => _standort is not null;

    /// <summary>The Schlauchstrecke; empty for none.</summary>
    [ObservableProperty]
    private IReadOnlyList<GeoPoint> _linie = [];

    /// <summary>A route the map moves to when it changes, so all of it shows; empty leaves the map where it is.</summary>
    [ObservableProperty]
    private IReadOnlyList<GeoPoint> _ausschnitt = [];

    [ObservableProperty]
    private IReadOnlyList<Kartenmarke> _marken = [];

    /// <summary>Where the phone is; null when it is not being looked for.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Standort))]
    private GeoFix? _fix;

    /// <summary>The full licence line of the map is open over it.</summary>
    [ObservableProperty]
    private bool _zeigtQuellen;

    /// <summary>The phone as a list of one, for the layer over the map; empty without a fix.</summary>
    public IReadOnlyList<Standortkreis> Standort
    {
        get
        {
            if (Fix is not { } fix)
            {
                return [];
            }

            var durchmesser = 2 * fix.AccuracyMetres / WebMercator.MetresPerPixel(fix.Position.Latitude, Map.Zoom);
            return [new Standortkreis(fix.Position, durchmesser > KreisMindestens ? durchmesser : 0)];
        }
    }

    /// <summary>The map moves along with the phone, until the user moves it.</summary>
    public bool Folgt { get; set; } = true;

    /// <summary>Centres the map on <paramref name="punkt"/>, close enough to see the streets around it.</summary>
    public void GeheZu(GeoPoint punkt) => Bewege(punkt, Math.Max(Map.Zoom, NaheZoom));

    /// <summary>Centres the map on <paramref name="punkt"/> at the zoom it has.</summary>
    public void Zentriere(GeoPoint punkt) => Bewege(punkt, Map.Zoom);

    /// <summary>Centres the map on <paramref name="punkt"/> at the zoom it has, while it follows the phone.</summary>
    public void Folge(GeoPoint punkt)
    {
        if (Folgt)
        {
            Bewege(punkt, Map.Zoom);
        }
    }

    /// <summary>How far <paramref name="pixel"/> on the screen are on the ground at <paramref name="punkt"/>, in metres.</summary>
    public double Meter(double pixel, GeoPoint punkt)
    {
        ArgumentNullException.ThrowIfNull(punkt);
        return pixel * WebMercator.MetresPerPixel(punkt.Latitude, Map.Zoom);
    }

    private void Bewege(GeoPoint punkt, double zoom)
    {
        _bewegtSelbst = true;
        Map.ChangeViewCommand.Execute(new MapViewChange(punkt, zoom));
        _bewegtSelbst = false;
    }

    [RelayCommand]
    private void Tippe(GeoPoint? punkt)
    {
        if (punkt is not null)
        {
            _getippt(punkt);
        }
    }

    [RelayCommand]
    private Task ZeigeStandort() => _standort?.Invoke() ?? Task.CompletedTask;

    [RelayCommand]
    private void QuellenZeigen() => ZeigtQuellen = !ZeigtQuellen;
}
