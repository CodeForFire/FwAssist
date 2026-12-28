using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Elevation;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.AppLogic.Tests;
using FwAssist.Helpers.Hydranten.Tests;
using FwAssist.Helpers.Stoppuhr.Tests;
using FwAssist.Testing;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

/// <summary>The helper with everything around it made up: phone, GPS, packs and clock.</summary>
internal sealed class Aufbau : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("fwassist-wf-").FullName;
    private List<Spiegel> _spiegel = [];

    public FakeTimeProvider Uhr { get; } = new();

    public IHelperSettings Speicher { get; init; } = new InMemoryHelperSettings();

    public FakeRegionPackLibrary Pakete { get; } = new();

    public FakeLocationSource Gps { get; } = new();

    public FakeAlarmSignal Alarm { get; } = new();

    public FakeBarometer Barometer { get; } = new() { Exists = false };

    public FakeScreenAwake Bildschirm { get; } = new();

    public FakeScreenReader Vorleser { get; } = new();

    public FakeSystemSettings Android { get; } = new();

    public FakeFileSaver Ablageort { get; } = new();

    /// <summary>A device that cannot save a file.</summary>
    public bool OhneAblageort { get; init; }

    /// <summary>A device without a position source.</summary>
    public bool OhneGps { get; init; }

    /// <summary>A device whose settings pages the app cannot open.</summary>
    public bool OhneAndroid { get; init; }

    public int KartenpaketeGeoeffnet { get; private set; }

    /// <summary>A pack over the whole test area, with heights when <paramref name="hoehe"/> gives them, by the metres east of the origin.</summary>
    public Aufbau MitPaket(Func<double, double>? hoehe = null, RoadEdge[]? strassen = null)
    {
        if (hoehe is not null)
        {
            var (ost, nord) = Utm32.FromGeo(RoadFixtures.At(0, 0));
            GeoTiffFixtures.Write(
                Path.Join(_ordner, InstalledRegionPack.ElevationFileName),
                new GeoTiffFixtures.Grid(ost - 500, nord + 500, 5, 800, 200),
                (e, _) => (float)hoehe(e - ost));
        }

        Pakete.Preinstall(new InstalledRegionPack(FakeRegionPackLibrary.Pack("ffb", "Musterkreis"), _ordner, HasRoads: strassen is not null, LacksHeights: hoehe is null));
        if (strassen is not null)
        {
            Pakete.Roads["ffb"] = new RoadNetwork(strassen);
        }

        return this;
    }

    /// <summary>The helper as it opens. One that finds a kept route again needs <see cref="OeffneMitStrecke"/>.</summary>
    public WasserfoerderungViewModel Oeffne()
    {
        var gelesen = Pakete.RoadReads.Count;
        var seite = Assert.IsType<WasserfoerderungViewModel>(new WasserfoerderungModule().CreateViewModel(new HelperServices(
            Uhr,
            new ManualTicker(),
            Maps: Pakete,
            Location: OhneGps ? null : Gps,
            DeviceOnlySettings: Speicher,
            ScreenReader: Vorleser,
            SystemSettings: OhneAndroid ? null : Android,
            OpenMapPacks: () => KartenpaketeGeoeffnet++,
            Awake: Bildschirm,
            Alarm: Alarm,
            Barometer: Barometer,
            FileSaver: OhneAblageort ? null : Ablageort)));

        // Without a UI thread the route would arrive while the page is being compared.
        Assert.True(
            Pakete.RoadReads.Count == gelesen || Pakete.RoadsReadGate is { Task.IsCompleted: false },
            $"A kept route is being found: open it with {nameof(OeffneMitStrecke)}, or hold it with {nameof(Pakete.RoadsReadGate)}.");
        _spiegel =
        [
            new(seite),
            new(seite.Einstellungen),
            new(seite.Planen),
            new(seite.Planen.Karte, nameof(KarteViewModel.Folgt)),
            new(seite.Planen.Strecke, nameof(SchlauchstreckeViewModel.Strecke), nameof(SchlauchstreckeViewModel.Gesetzt), nameof(SchlauchstreckeViewModel.IsOffen)),
            new(seite.Planen.Zugang),
            new(seite.Planen.Gpx),
            new(seite.Abfahren),
            new(seite.Abfahren.Karte, nameof(KarteViewModel.Folgt)),
            new(seite.Abfahren.Strecke, nameof(SchlauchstreckeViewModel.Strecke), nameof(SchlauchstreckeViewModel.Gesetzt), nameof(SchlauchstreckeViewModel.IsOffen)),
            new(seite.Abfahren.Zugang),
            new(seite.Abfahren.Gpx),
        ];
        seite.Enter();
        PruefeSeite();
        return seite;
    }

    /// <summary>The helper opened with the route kept on PLANEN: compared while the route is being found, and again once it is there.</summary>
    public async Task<WasserfoerderungViewModel> OeffneMitStrecke()
    {
        var tor = new TaskCompletionSource();
        Pakete.RoadsReadGate = tor;
        var seite = Oeffne();
        Assert.True(seite.Planen.IsRechnet);

        Pakete.RoadsReadGate = null;
        tor.SetResult();
        await seite.Planen.Berechnung;
        await seite.Planen.Strecke.Pruefung;
        PruefeSeite();
        return seite;
    }

    /// <summary>The helper on ABFAHREN, recording from the origin on.</summary>
    public WasserfoerderungViewModel OeffneUndStarte()
    {
        var seite = Oeffne();
        seite.IsAbfahren = true;
        seite.Abfahren.StartenCommand.Execute(null);
        Fix(0);
        return seite;
    }

    public void Fix(double x, double y = 0, double genauigkeit = 4, bool isEarlier = false)
    {
        Gps.Move(RoadFixtures.At(x, y), Uhr.GetUtcNow(), genauigkeit, isEarlier);
        PruefeSeite();
    }

    /// <summary>Every value on the page last opened is the one its view model holds.</summary>
    public void PruefeSeite() => _spiegel.ForEach(s => s.Pruefe());

    /// <summary>Drives east at 10 m/s, one fix a second, until <paramref name="bis"/> metres or <paramref name="halt"/>.</summary>
    public double Fahre(double von, double bis, Func<bool>? halt = null)
    {
        for (var x = von + 10; x <= bis; x += 10)
        {
            Uhr.Advance(TimeSpan.FromSeconds(1));
            Fix(x);
            if (halt?.Invoke() == true)
            {
                return x;
            }
        }

        return bis;
    }

    public void Dispose() => Directory.Delete(_ordner, recursive: true);
}
