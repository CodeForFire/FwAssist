using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Location;
using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// PLANEN (#14): Wasserentnahme and Wasserabgabe are set on the map, the Schlauchstrecke between
/// them is routed along streets and paths, Wegpunkte pull it onto another way, and the pumps are
/// placed along it. What the user set is kept on the phone; the route is found anew from it.
/// </summary>
public sealed partial class PlanenViewModel : ObservableObject
{
    public const string EntnahmeText = "Wasserentnahme setzen: tippe auf die Karte.";

    public const string AbgabeText = "Wasserabgabe setzen: tippe auf die Karte.";

    public const string WegpunktText = "Wegpunkt setzen: tippe auf den Weg, den der Schlauch nehmen soll.";

    public const string VersetzenText = "Tippe auf die Strecke, wo die Pumpe stehen soll, oder auf eine andere Pumpe.";

    public const string OhneKarteText = "Keine Karte auf diesem Gerät. Kartenpakete unter Einstellungen laden.";

    public const string RechnetText = "Strecke wird berechnet …";

    public const string OhneHoehenText = "Dem Kartenpaket fehlen die Höhen. Unter Einstellungen → Kartenpakete HÖHEN LADEN.";

    public const string StandortSuchtText = "Suche Standort …";

    public const string LoeschText = "Entnahme, Abgabe und Wegpunkte werden gelöscht.";

    private const string StandortErklaerung = "MEIN STANDORT braucht den Standort des Geräts, um ihn auf der Karte zu zeigen. Er wird nicht gespeichert und nicht gesendet.";

    private const string PlanKey = WasserfoerderungModule.HelperId + ".plan";

    // A fix this close, in metres, ends the search for the phone, or the time does.
    private const double GenauGenug = 15;

    // A tap this close to the chosen Wegpunkt, in dp, is on its mark and not a new place for it.
    private const double Markenradius = 22;

    private static readonly TimeSpan SuchdauerMax = TimeSpan.FromSeconds(20);

    // What a Kartenpaket helps with; the Status may go on after it.
    private static readonly string[] Paketmeldungen =
        [OhneKarteText, OhneHoehenText, Streckenplaner.OhnePaketText, Streckenplaner.OhneStrassennetzText];

    private readonly Kartenbestand _bestand;
    private readonly IHelperSettings _deviceOnly;
    private readonly Standortquelle _quelle;
    private readonly TimeProvider _time;
    private readonly Action? _kartenpakete;
    private readonly Streckenplaner _planer;
    private readonly List<GeoPoint> _wegpunkte = [];
    private GeoPoint? _entnahme;
    private GeoPoint? _abgabe;
    private int _lauf;

    // The pumps set by hand for the route being found; null when it takes over those on screen.
    private IReadOnlyList<int>? _vorgabe;
    private DateTimeOffset _suchtSeit;

    public PlanenViewModel(
        EinstellungenViewModel einstellungen,
        Kartenbestand bestand,
        IHelperSettings deviceOnly,
        Standortquelle quelle,
        TimeProvider time,
        ISystemSettings? android = null,
        Action? kartenpakete = null,
        IFileSaver? speicher = null)
    {
        ArgumentNullException.ThrowIfNull(einstellungen);
        ArgumentNullException.ThrowIfNull(bestand);
        ArgumentNullException.ThrowIfNull(deviceOnly);
        ArgumentNullException.ThrowIfNull(quelle);
        ArgumentNullException.ThrowIfNull(time);
        Einstellungen = einstellungen;
        _bestand = bestand;
        _deviceOnly = deviceOnly;
        _quelle = quelle;
        _time = time;
        _kartenpakete = kartenpakete;
        _planer = new Streckenplaner(bestand);
        Karte = new KarteViewModel(bestand, Tippe, quelle.IsVerfuegbar ? SucheStandort : null);
        Strecke = new SchlauchstreckeViewModel(einstellungen, Karte, Merke, _planer.IstErreichbarAsync);
        Gpx = new GpxAusgabe(Strecke, speicher, "geplant", () => true);
        Zugang = new Standortzugang(quelle, android, StandortErklaerung, SucheStandort);
        quelle.Fix += OnFix;
        Zugang.PropertyChanged += (_, _) => StatusGeaendert();
        Strecke.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(SchlauchstreckeViewModel.Versetzt) or nameof(SchlauchstreckeViewModel.Plan) or nameof(SchlauchstreckeViewModel.Abstandsfrage))
            {
                StatusGeaendert();
            }
        };
        bestand.Geaendert += (_, _) =>
        {
            StatusGeaendert();
            Berechne();
        };
        einstellungen.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(EinstellungenViewModel.Auftrag))
            {
                return;
            }

            // The pumps on screen are reset by the Strecke; those of the route being found here.
            if (_vorgabe is not null)
            {
                _vorgabe = [];
                Merke();
            }

            // Without a route the mark of the Wasserabgabe is drawn here, and it shows what stands there.
            if (Strecke.Strecke is null)
            {
                Strecke.ZeigeWeitere(WeitereMarken());
            }
        };
        Berechne(Rehydrate());
    }

    public EinstellungenViewModel Einstellungen { get; }

    public KarteViewModel Karte { get; }

    public SchlauchstreckeViewModel Strecke { get; }

    public GpxAusgabe Gpx { get; }

    public Standortzugang Zugang { get; }

    /// <summary>The routing under way, for a test to await.</summary>
    public Task Berechnung { get; private set; } = Task.CompletedTask;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEinstellungen))]
    [NotifyPropertyChangedFor(nameof(IsKarte))]
    [NotifyPropertyChangedFor(nameof(IsAbschnitte))]
    private Ansicht _ansicht;

    /// <summary>The next tap sets a Wegpunkt.</summary>
    [ObservableProperty]
    private bool _setztWegpunkt;

    /// <summary>The place in the order of the Wegpunkt being moved or deleted (#317), from 0; null while none is.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWegpunktGewaehlt))]
    private int? _gewaehlterWegpunkt;

    /// <summary>The route is being found.</summary>
    [ObservableProperty]
    private bool _isRechnet;

    /// <summary>Why there is no route, in German; null when there is one or none was asked for.</summary>
    [ObservableProperty]
    private string? _fehler;

    [ObservableProperty]
    private bool _suchtStandort;

    /// <summary>STRECKE LÖSCHEN was tapped and waits for the second tap.</summary>
    [ObservableProperty]
    private bool _fragtLoeschen;

    public bool IsEinstellungen => Ansicht == Ansicht.Einstellungen;

    public bool IsKarte => Ansicht == Ansicht.Karte;

    public bool IsAbschnitte => Ansicht == Ansicht.Abschnitte;

    public bool HasPunkte => _entnahme is not null;

    public bool HasWegpunkte => _wegpunkte.Count > 0;

    public bool IsWegpunktGewaehlt => GewaehlterWegpunkt is not null;

    /// <summary>The way to a Wegpunkt without hitting its mark; also without a route, which a Wegpunkt may be the reason for.</summary>
    public bool ZeigtWegpunktAendern => HasWegpunkte && (ZeigtStrecke || ZeigtSetzen);

    /// <summary>The button under the settings.</summary>
    public string WeiterLabel => HasPunkte ? "ZUR KARTE" : "WASSERENTNAHME AUF DER KARTE SETZEN";

    /// <summary>The totals and the buttons under them: a route is there, no other one is being found and nothing is being set on it.</summary>
    public bool ZeigtStrecke => Strecke.HasPlan && !IsRechnet && !SetztWegpunkt && !IsWegpunktGewaehlt && !Strecke.IsVersetzen;

    /// <summary>The buttons while there is no route to show: back to the settings, or start over.</summary>
    public bool ZeigtSetzen => !Strecke.HasPlan && !SetztWegpunkt && !IsWegpunktGewaehlt;

    /// <summary>What to do next, or what is missing, in German; null when all is said on the page.</summary>
    public string? Status =>
        _bestand.Fehler ?? Zugang.Meldung ?? Naechstes;

    // The first thing that applies, from what blocks everything to what is only missing.
    private string? Naechstes => this switch
    {
        { SuchtStandort: true, Karte.Fix: null } => StandortSuchtText,
        { Karte.HasMap: false } => OhneKarteText,
        { _entnahme: null } => EntnahmeText,
        { _abgabe: null } => AbgabeText,
        { SetztWegpunkt: true } => WegpunktText,
        { GewaehlterWegpunkt: { } stelle } => Fehler is null ? WegpunktVersetzenText(stelle) : $"{Fehler} {WegpunktVersetzenText(stelle)}",
        { Strecke.HasAbstandsfrage: true } => null,
        { Strecke.IsVersetzen: true } => VersetzenText,
        { IsRechnet: true } => RechnetText,
        { Fehler: { } fehler } => fehler,
        { _entnahme: { } entnahme } when _bestand.FehlenHoehenBei(entnahme) => OhneHoehenText,
        _ => null,
    };

    /// <summary>The button under <see cref="Status"/> that does something about it; null for none.</summary>
    public string? StatusAktion => this switch
    {
        { _bestand.Fehler: not null } => null,
        { Zugang.Meldung: not null } => Zugang.Aktion,
        _ => _kartenpakete is not null && Status is { } status && Paketmeldungen.Any(m => status.StartsWith(m, StringComparison.Ordinal))
            ? "ZU DEN KARTENPAKETEN"
            : null,
    };

    /// <summary>What to do with the chosen Wegpunkt; its number makes a screen reader say each one.</summary>
    public static string WegpunktVersetzenText(int stelle) => $"{Wegpunktname(stelle)} versetzen: tippe auf die Karte.";

    /// <summary>The tab was left, or the helper: what only runs on screen stops.</summary>
    public void Verlasse()
    {
        BeendeSuche();
        Karte.Fix = null;
        Zugang.Verwerfe();
    }

    /// <summary>System Back closes what is open, then goes back a page. False on the first one.</summary>
    public bool GeheZurueck()
    {
        if (Karte.ZeigtQuellen)
        {
            Karte.ZeigtQuellen = false;
        }
        else if (FragtLoeschen)
        {
            FragtLoeschen = false;
        }
        else if (IsAbschnitte)
        {
            Ansicht = Ansicht.Karte;
        }
        else if (SetztWegpunkt)
        {
            SetztWegpunkt = false;
        }
        else if (IsWegpunktGewaehlt)
        {
            GewaehlterWegpunkt = null;
        }
        else if (Strecke.HasAbstandsfrage)
        {
            Strecke.SchliesseFrage();
        }
        else if (Strecke.IsVersetzen)
        {
            Strecke.Versetzt = null;
        }
        else if (IsKarte)
        {
            Ansicht = Ansicht.Einstellungen;
        }
        else
        {
            return false;
        }

        return true;
    }

    [RelayCommand]
    private void ZeigeEinstellungen()
    {
        SetztWegpunkt = false;
        GewaehlterWegpunkt = null;
        Strecke.Versetzt = null;
        Ansicht = Ansicht.Einstellungen;
    }

    [RelayCommand]
    private void ZeigeKarte() => Ansicht = Ansicht.Karte;

    [RelayCommand]
    private void ZeigeAbschnitte()
    {
        Gpx.Verwerfe();
        Ansicht = Ansicht.Abschnitte;
    }

    [RelayCommand]
    private void WegpunktSetzen() => SetztWegpunkt = true;

    [RelayCommand]
    private void WegpunktAbbrechen() => SetztWegpunkt = false;

    /// <summary>Chooses the first Wegpunkt along the hose.</summary>
    [RelayCommand]
    private void WegpunktAendern() => WaehleUndZeige(0);

    /// <summary>The next Wegpunkt along the hose, after the last one the first again.</summary>
    [RelayCommand(CanExecute = nameof(HasMehrereWegpunkte))]
    private void NaechsterWegpunkt() => WaehleUndZeige(GewaehlterWegpunkt is { } stelle ? (stelle + 1) % _wegpunkte.Count : 0);

    [RelayCommand]
    private void WegpunktFertig() => GewaehlterWegpunkt = null;

    /// <summary>The chosen Wegpunkt goes, the others stay.</summary>
    [RelayCommand]
    private void WegpunktLoeschen()
    {
        if (GewaehlterWegpunkt is { } stelle)
        {
            _wegpunkte.RemoveAt(stelle);
            GewaehlterWegpunkt = null;
            Berechne([]);
        }
    }

    /// <summary>All Wegpunkte go, and the route takes the shortest way again.</summary>
    [RelayCommand]
    private void WegpunkteLoeschen()
    {
        GewaehlterWegpunkt = null;
        _wegpunkte.Clear();
        SetztWegpunkt = false;
        Berechne([]);
    }

    /// <summary>Asks first: the plan is not found again by itself.</summary>
    [RelayCommand]
    private void Loeschen() => FragtLoeschen = true;

    [RelayCommand]
    private void Behalten() => FragtLoeschen = false;

    [RelayCommand]
    private void WirklichLoeschen()
    {
        FragtLoeschen = false;
        (_entnahme, _abgabe) = (null, null);
        GewaehlterWegpunkt = null;
        _wegpunkte.Clear();
        SetztWegpunkt = false;
        Ansicht = Ansicht.Karte;
        Berechne([]);
    }

    [RelayCommand]
    private async Task HandleStatus()
    {
        if (Zugang.Meldung is not null)
        {
            await Zugang.HandleCommand.ExecuteAsync(null);
        }
        else
        {
            _kartenpakete?.Invoke();
        }
    }

    partial void OnSetztWegpunktChanged(bool value) => StatusGeaendert();

    partial void OnGewaehlterWegpunktChanged(int? value)
    {
        Strecke.ZeigeWeitere(WeitereMarken());
        StatusGeaendert();
    }

    partial void OnIsRechnetChanged(bool value) => StatusGeaendert();

    partial void OnFehlerChanged(string? value) => StatusGeaendert();

    partial void OnSuchtStandortChanged(bool value) => StatusGeaendert();

    private void Tippe(GeoPoint punkt)
    {
        Zugang.Verwerfe();
        if (_entnahme is null)
        {
            _entnahme = punkt;
        }
        else if (_abgabe is null)
        {
            _abgabe = punkt;
        }
        else if (SetztWegpunkt)
        {
            _wegpunkte.Insert(Stelle(punkt), punkt);
            SetztWegpunkt = false;
        }
        else if (Strecke.IsVersetzen)
        {
            Strecke.Tippe(punkt);
            return;
        }
        else if (!VersetzeWegpunkt(punkt))
        {
            return;
        }

        Berechne([]);
    }

    // A tap on a Wegpunkt chooses it, one elsewhere moves the chosen one there. True when it moved.
    private bool VersetzeWegpunkt(GeoPoint punkt)
    {
        if (!HasWegpunkte)
        {
            return false;
        }

        var naechster = _wegpunkte.Select((w, i) => (Stelle: i, Abstand: GeoMath.Metres(w, punkt))).MinBy(w => w.Abstand);
        var weite = naechster.Stelle == GewaehlterWegpunkt ? Markenradius : SchlauchstreckeViewModel.Tippweite;
        if (naechster.Abstand <= Karte.Meter(weite, punkt))
        {
            GewaehlterWegpunkt = naechster.Stelle;
            return false;
        }

        if (GewaehlterWegpunkt is not { } stelle)
        {
            return false;
        }

        // Elsewhere along the hose it may come before or after others.
        _wegpunkte.RemoveAt(stelle);
        var neu = Stelle(punkt);
        _wegpunkte.Insert(neu, punkt);
        GewaehlterWegpunkt = neu;

        // The mark moves at once; the route follows when it is found.
        Strecke.ZeigeWeitere(WeitereMarken());
        return true;
    }

    private bool HasMehrereWegpunkte => _wegpunkte.Count > 1;

    // Chosen by a button, the Wegpunkt may lie outside the part of the map on screen.
    private void WaehleUndZeige(int stelle)
    {
        if (stelle < _wegpunkte.Count)
        {
            GewaehlterWegpunkt = stelle;
            Karte.Zentriere(_wegpunkte[stelle]);
        }
    }

    // Where a new Wegpunkt goes among the others: by how far along the route it is, so the hose does
    // not run back and forth. Without a route the straight line through all points stands in for it.
    private int Stelle(GeoPoint punkt)
    {
        var verlauf = new RouteCourse(Strecke.Strecke?.Linie ?? [.. new[] { _entnahme }.Concat(_wegpunkte).Append(_abgabe).OfType<GeoPoint>()]);
        var bei = verlauf.Project(punkt).Along;
        return _wegpunkte.Count(w => verlauf.Project(w).Along < bei);
    }

    // Finds the route anew: with the pumps at vorgabe, or with those it would have had anyway.
    private void Berechne(IReadOnlyList<int>? vorgabe = null)
    {
        _vorgabe = vorgabe ?? _vorgabe;

        // A place on the old route may be another one on the new.
        Strecke.Versetzt = null;
        OnPropertyChanged(nameof(HasPunkte));
        OnPropertyChanged(nameof(HasWegpunkte));
        OnPropertyChanged(nameof(ZeigtWegpunktAendern));
        NaechsterWegpunktCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(WeiterLabel));

        // At once: the app may be killed while the route is being found.
        Merke();
        Berechnung = BerechneAsync(++_lauf);
    }

    private async Task BerechneAsync(int lauf)
    {
        Fehler = null;
        if (_entnahme is not { } entnahme || _abgabe is not { } abgabe)
        {
            IsRechnet = false;
            _vorgabe = null;
            Strecke.Zeige(null, [], WeitereMarken(null));
            StatusGeaendert();
            return;
        }

        IsRechnet = true;
        Strecke? strecke = null;
        string? fehler = null;
        try
        {
            strecke = await _planer.PlaneAsync([entnahme, .. _wegpunkte, abgabe]);
        }
        catch (RegionPackException e)
        {
            fehler = e.Message;
        }

        if (lauf != _lauf)
        {
            return;
        }

        var gesetzt = Gesetzt;
        _vorgabe = null;
        Strecke.Zeige(strecke, gesetzt, WeitereMarken(strecke));
        Fehler = fehler;
        IsRechnet = false;
        Merke();
    }

    private List<Kartenmarke> WeitereMarken() => WeitereMarken(Strecke.Strecke);

    // The Wegpunkte, the chosen one with its name. Without a route the two ends stay on the map too,
    // so the user sees what was asked for.
    private List<Kartenmarke> WeitereMarken(Strecke? strecke)
    {
        List<Kartenmarke> marken =
        [
            .. _wegpunkte.Select((w, i) => i == GewaehlterWegpunkt
                ? new Kartenmarke(w, Markenart.Wegpunkt, string.Empty, Wegpunktname(i), IsGewaehlt: true)
                : new Kartenmarke(w, Markenart.Wegpunkt, string.Empty, string.Empty)),
        ];
        if (strecke is null && _abgabe is { } abgabe)
        {
            marken.Add(Kartenmarke.Wasserabgabe(abgabe, Einstellungen.Auftrag));
        }

        if (strecke is null && _entnahme is { } entnahme)
        {
            marken.Add(new Kartenmarke(entnahme, Markenart.Entnahme, "1", "Entnahme"));
        }

        return marken;
    }

    private static string Wegpunktname(int stelle) => $"Wegpunkt {Formatting.Number(stelle + 1)}";

    private IReadOnlyList<int> Gesetzt => _vorgabe ?? Strecke.Gesetzt;

    // "Entnahme|Abgabe|Wegpunkt;Wegpunkt|350,600".
    private void Merke()
    {
        if (_entnahme is not { } entnahme)
        {
            _deviceOnly.Set(PlanKey, string.Empty);
            return;
        }

        var text = string.Join(
            '|',
            Ablage.Punkt(entnahme),
            _abgabe is null ? string.Empty : Ablage.Punkt(_abgabe),
            string.Join(';', _wegpunkte.Select(Ablage.Punkt)),
            Ablage.Meter(Gesetzt));
        _deviceOnly.Set(PlanKey, text);
    }

    private IReadOnlyList<int> Rehydrate()
    {
        var teile = (_deviceOnly.Get(PlanKey) ?? string.Empty).Split('|');
        if (teile.Length != 4 || Ablage.LiesPunkt(teile[0]) is not { } entnahme)
        {
            return [];
        }

        _entnahme = entnahme;
        _abgabe = Ablage.LiesPunkt(teile[1]);
        _wegpunkte.AddRange(teile[2].Split(';').Select(Ablage.LiesPunkt).OfType<GeoPoint>());
        Karte.GeheZu(entnahme);
        return Ablage.LiesMeter(teile[3]);
    }

    private async Task SucheStandort()
    {
        if (Karte.Fix is { } fix)
        {
            Karte.GeheZu(fix.Position);
        }

        if (SuchtStandort)
        {
            return;
        }

        SuchtStandort = true;
        Karte.Fix = null;
        _suchtSeit = _time.GetUtcNow();
        if (!await Zugang.StarteAsync(this))
        {
            SuchtStandort = false;
        }
    }

    // The first fix moves the map; better ones only move the dot, until one is good enough.
    private void OnFix(object? sender, GeoFixEventArgs e)
    {
        if (!SuchtStandort)
        {
            return;
        }

        if (Karte.Fix is null)
        {
            Karte.GeheZu(e.Fix.Position);
        }

        if (Karte.Fix is not { } bester || e.Fix.AccuracyMetres <= bester.AccuracyMetres)
        {
            Karte.Fix = e.Fix;
        }

        StatusGeaendert();
        if (Karte.Fix is { AccuracyMetres: <= GenauGenug } || _time.GetUtcNow() - _suchtSeit >= SuchdauerMax)
        {
            BeendeSuche();
        }
    }

    private void BeendeSuche()
    {
        SuchtStandort = false;
        _quelle.Beende(this);
    }

    private void StatusGeaendert()
    {
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(StatusAktion));
        OnPropertyChanged(nameof(ZeigtStrecke));
        OnPropertyChanged(nameof(ZeigtSetzen));
        OnPropertyChanged(nameof(ZeigtWegpunktAendern));
    }
}
