using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Location;
using FwAssist.Core;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// ABFAHREN (#14): the way of the hose is driven and recorded from the Wasserentnahme on. Where the
/// pressure runs out, a Verstärkerpumpe is marked and an alarm sounds until it is confirmed. It
/// says how much pressure is left, never how far it is to the next pump, because the terrain ahead
/// is not known. The recording is Einsatz data: it is kept on this phone only, so it survives the
/// app being killed, until the user deletes it.
/// </summary>
public sealed partial class AbfahrenViewModel : ObservableObject
{
    /// <summary>The Wasserentnahme is taken from a fix at least this accurate, in metres.</summary>
    public const double StartGenauigkeit = 15;

    /// <summary>A fix worse than this, in metres, says too little about the way.</summary>
    public const double FahrtGenauigkeit = 30;

    /// <summary>
    /// The way grows once the phone has moved this far, in metres: closer, a standing phone's
    /// wandering position would add length no hose has.
    /// </summary>
    public const double Punktabstand = 10;

    /// <summary>A stretch without a position counts as a gap from this length on, in metres.</summary>
    public const double Lueckenlaenge = 30;

    public const string OhneHoehenText = "Ohne Höhen gerechnet, als wäre alles eben. Bergauf früher eine Pumpe setzen.";

    public const string BarometerText = "Höhenunterschiede vom Barometer des Geräts: Fenster und Lüftung beim Fahren nicht verstellen.";

    public const string UngenauText = "GPS zu ungenau. Die Strecke wächst erst weiter, wenn es besser wird.";

    public const string ZurueckText = "Verlässt du die Seite, pausiert die Aufzeichnung. Noch einmal Zurück verlässt sie.";

    public const string LoeschText = "Die aufgezeichnete Strecke mit allen Pumpen wird gelöscht.";

    private const string StandortErklaerung = "Die Aufzeichnung braucht den Standort des Geräts. Die Strecke bleibt auf diesem Gerät, bis du sie löschst, und wird nicht gesendet.";

    private const string KopfKey = WasserfoerderungModule.HelperId + ".fahrt";
    private const string PunkteKey = WasserfoerderungModule.HelperId + ".fahrt.punkte";
    private const string FrageKey = WasserfoerderungModule.HelperId + ".fahrt.frage";
    private const string Laufend = "laeuft";
    private const string Beendet = "beendet";
    private const string Offen = "offen";

    /// <summary>Fixes further apart than this mean the position was gone for a while.</summary>
    private static readonly TimeSpan Lueckendauer = TimeSpan.FromSeconds(10);

    // How often the points are written: each write takes the whole list. A pump is written at once.
    private static readonly TimeSpan Schreibabstand = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan ZurueckFrist = TimeSpan.FromSeconds(5);

    private readonly Kartenbestand _bestand;
    private readonly IHelperSettings _deviceOnly;
    private readonly Standortquelle _quelle;
    private readonly IBarometer? _barometer;
    private readonly IAlarmSignal? _alarm;
    private readonly IScreenAwake? _awake;
    private readonly TimeProvider _time;
    private readonly List<Streckenpunkt> _punkte = [];
    private List<int> _pumpen = [];

    // How many of _pumpen the user knows of; the rest is what the alarm is about.
    private int _bestaetigt;
    private Hoehenquelle _hoehen;
    private double? _druck;

    // When the last usable fix came; null when the recording was interrupted since.
    private DateTimeOffset? _letzterFix;
    private DateTimeOffset _geschrieben;
    private DateTimeOffset? _zurueckGefragt;
    private bool _isDa;

    // WASSERABGABE SETZEN was tapped, and whether the last pump may go is not answered yet.
    private bool _fragtWeglassen;

    // The pumps left out at the Behälter. WEITER AUFZEICHNEN needs them again.
    private List<int> _weggelassen = [];

    public AbfahrenViewModel(
        EinstellungenViewModel einstellungen,
        Kartenbestand bestand,
        IHelperSettings deviceOnly,
        Standortquelle quelle,
        TimeProvider time,
        IBarometer? barometer = null,
        IAlarmSignal? alarm = null,
        IScreenAwake? awake = null,
        ISystemSettings? android = null,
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
        _barometer = barometer;
        _alarm = alarm;
        _awake = awake;
        Karte = new KarteViewModel(bestand, p => Strecke?.Tippe(p), FolgeWieder);
        Strecke = new SchlauchstreckeViewModel(einstellungen, Karte, PumpenVersetzt);
        Gpx = new GpxAusgabe(Strecke, speicher, "aufgezeichnet", () => _hoehen == Hoehenquelle.Kartenpaket);
        Zugang = new Standortzugang(quelle, android, StandortErklaerung, WeiterAsync);
        Zugang.PropertyChanged += (_, _) => Geaendert();
        Strecke.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(SchlauchstreckeViewModel.Versetzt) or nameof(SchlauchstreckeViewModel.Plan) or nameof(SchlauchstreckeViewModel.Abstandsfrage))
            {
                Geaendert();
            }
        };
        quelle.Fix += OnFix;
        if (barometer is not null)
        {
            // Smoothed: a single reading jumps by half a metre and more.
            barometer.PressureChanged += (_, e) => _druck = _druck is { } p ? p + (0.2 * (e.Hectopascal - p)) : e.Hectopascal;
        }

        Rehydrate();
    }

    public EinstellungenViewModel Einstellungen { get; }

    public KarteViewModel Karte { get; }

    public SchlauchstreckeViewModel Strecke { get; }

    public GpxAusgabe Gpx { get; }

    public Standortzugang Zugang { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEinstellungen))]
    [NotifyPropertyChangedFor(nameof(IsKarte))]
    [NotifyPropertyChangedFor(nameof(IsAbschnitte))]
    private Ansicht _ansicht;

    /// <summary>AUFZEICHNUNG STARTEN was tapped, and the GPS is not yet accurate enough for the Wasserentnahme.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    private bool _sucht;

    /// <summary>The way is being recorded.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFertig))]
    [NotifyPropertyChangedFor(nameof(ZeigtFahrt))]
    [NotifyPropertyChangedFor(nameof(ZeigtFahrtknoepfe))]
    [NotifyPropertyChangedFor(nameof(ZeigtStrecke))]
    [NotifyPropertyChangedFor(nameof(Status))]
    private bool _laeuft;

    [ObservableProperty]
    private bool _fragtLoeschen;

    public bool IsEinstellungen => Ansicht == Ansicht.Einstellungen;

    public bool IsKarte => Ansicht == Ansicht.Karte;

    public bool IsAbschnitte => Ansicht == Ansicht.Abschnitte;

    public bool HasFahrt => _punkte.Count > 0;

    /// <summary>A recording is there and has ended.</summary>
    public bool IsFertig => HasFahrt && !Laeuft;

    /// <summary>A pump is needed and the user has not confirmed it.</summary>
    public bool IsAlarm => Laeuft && _bestaetigt < _pumpen.Count;

    public bool ZeigtFahrt => Laeuft && !IsAlarm;

    /// <summary>The buttons under the drive; the question about a pump very close by takes their place.</summary>
    public bool ZeigtFahrtknoepfe => ZeigtFahrt && !Strecke.HasAbstandsfrage;

    public bool ZeigtStrecke => IsFertig && !Strecke.IsVersetzen && !HasWeglassfrage;

    /// <summary>
    /// "Pumpe 3 reicht bis zum Behälter. Pumpe 4 weglassen?" (#304). Only at the end is it known which
    /// pump is the last one, so the alarm asked for one that a Behälter may not need. The crew was
    /// told to put it there: it only goes when the user says so. All that are not needed are one
    /// question, so a second stray tap answers nothing unread. Null while nothing is asked.
    /// </summary>
    public string? Weglassfrage
    {
        get
        {
            if (!_fragtWeglassen || LetzteNoetige is not { } n || Strecke.Plan is not { } plan)
            {
                return null;
            }

            var reicht = n == 1 ? "Die Pumpe an der Entnahme" : $"Pumpe {Formatting.Number(n)}";
            var weg = n + 1 == plan.Pumpen ? $"Pumpe {Formatting.Number(plan.Pumpen)}" : $"Pumpen {Formatting.Number(n + 1)} bis {Formatting.Number(plan.Pumpen)}";
            return $"{reicht} reicht bis zum Behälter. {weg} weglassen?";
        }
    }

    public bool HasWeglassfrage => Weglassfrage is not null;

    /// <summary>The button under the settings.</summary>
    public string StartLabel => HasFahrt ? "ZUR AUFZEICHNUNG" : "AUFZEICHNUNG STARTEN";

    public string? Status =>
        _bestand.Fehler ?? Zugang.Meldung ?? Lage;

    private string? Lage => this switch
    {
        { Sucht: true } => SuchtText,
        { Strecke.ZeigtVersetzen: true } => PlanenViewModel.VersetzenText,
        { Laeuft: false } => null,
        { _zurueckGefragt: not null } => ZurueckText,
        { Karte.Fix.AccuracyMetres: > FahrtGenauigkeit } => UngenauText,
        _ => HoehenText,
    };

    public string? StatusAktion => _bestand.Fehler is null ? Zugang.Aktion : null;

    /// <summary>"AUFZEICHNUNG LÄUFT · GPS ± 4 M".</summary>
    public string FahrtTitel => Karte.Fix is { } fix && _letzterFix is not null
        ? $"AUFZEICHNUNG LÄUFT · GPS ± {Formatting.Number((int)Math.Ceiling(fix.AccuracyMetres))} M"
        : "AUFZEICHNUNG WARTET AUF GPS";

    /// <summary>"2,4 bar", what friction and height may still use up before a pump is needed.</summary>
    public string RestText => Anzeige.Bar(Rest);

    /// <summary>The share of the available pressure used up, 0 to 1. Downhill there is more than at the pump.</summary>
    public double Verbraucht => Strecke.Plan is { } p ? Math.Clamp((double)(1m - (Rest / p.Auftrag.Verfuegbar)), 0, 1) : 0;

    /// <summary>"4,1 von 6,5 bar verbraucht".</summary>
    public string VerbrauchtText
    {
        get
        {
            var verfuegbar = Einstellungen.Auftrag.Verfuegbar;
            var rest = Math.Floor(Rest * 10m) / 10m;
            return rest > verfuegbar
                ? $"Bergab {Anzeige.Zahl(rest - verfuegbar)}\u00A0bar gewonnen"
                : $"{Anzeige.Zahl(verfuegbar - rest)} von {Anzeige.Zahl(verfuegbar)}\u00A0bar verbraucht";
        }
    }

    /// <summary>"Seit Pumpe 2: 150 m · +23 m".</summary>
    public string SeitPumpeText => Strecke.Plan is { Pumpen: > 0 } p
        ? $"Seit {(p.Pumpen == 1 ? "der Entnahme" : $"Pumpe {p.Pumpen}")}: {Anzeige.Meter(p.Abschnitte[^1].Laenge)} · {Anzeige.Hoehe(p.Abschnitte[^1].Hoehe)}"
        : string.Empty;

    /// <summary>"Gesamt: 500 m · 1 Verstärkerpumpe".</summary>
    public string GesamtText => Strecke.Plan is { } p ? $"Gesamt: {Anzeige.Meter(p.Laenge)} · {Anzeige.Verstaerkerpumpen(p.Verstaerkerpumpen)}" : string.Empty;

    /// <summary>"VERSTÄRKERPUMPE 3", or both when a second one was reached before the first was confirmed.</summary>
    public string AlarmTitel => (IsAlarm, _pumpen.Count - _bestaetigt) switch
    {
        (false, _) => string.Empty,
        (_, 1) => $"VERSTÄRKERPUMPE {_pumpen.Count + 1}",
        _ => $"VERSTÄRKERPUMPEN {_bestaetigt + 2} BIS {_pumpen.Count + 1}",
    };

    /// <summary>"bei 600 m, 60 m hinter dir".</summary>
    public string AlarmText
    {
        get
        {
            if (!IsAlarm || Strecke.Plan is not { } plan)
            {
                return string.Empty;
            }

            var hinter = plan.Laenge - _pumpen[^1];
            var bei = $"bei {string.Join(" und ", _pumpen.Skip(_bestaetigt).Select(Anzeige.Meter))}";
            return $"{bei}, {Anzeige.Meter(hinter)} hinter dir";
        }
    }

    /// <summary>The section that ends at the pump of the alarm: "Abschnitt 2: 250 m · +34 m · 13 B-Schläuche".</summary>
    public string AlarmAbschnitt => AlarmZeile is { } z ? $"Abschnitt {z.Nummer}: {z.Angaben}" : string.Empty;

    public string AlarmDruck => AlarmZeile is { } z ? $"{z.DruckLabel} {z.Druck}" : string.Empty;

    // The number of the first pump that reaches the Behälter, when others stand behind it.
    private int? LetzteNoetige =>
        IsFertig && Strecke.Plan is { ZuSteilAb: null, Auftrag.IsBehaelter: true } p
            ? Enumerable.Range(1, p.Verstaerkerpumpen).Where(n => Pumpenplaner.ReichtZurAbgabe(p.Auftrag, p.Profil, p.Standorte[n - 1])).Select(n => (int?)n).FirstOrDefault()
            : null;

    // Which recording and which settings the question and the pumps left out belong to.
    private string Herkunft
    {
        get
        {
            var a = Einstellungen.Auftrag;
            var punkte = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Ablage.Punkte(_punkte))));
            return string.Create(CultureInfo.InvariantCulture, $"{punkte};{Ablage.Meter(_pumpen)};{a.Schlauch.Art};{a.Leitungen};{a.Foerderstrom};{a.Ausgangsdruck};{a.Eingangsdruck};{a.Restdruck}");
        }
    }

    private AbschnittZeile? AlarmZeile => IsAlarm && Strecke.Abschnitte.Count > _pumpen.Count - 1 ? Strecke.Abschnitte[_pumpen.Count - 1] : null;

    private string SuchtText => Karte.Fix is { } fix
        ? $"GPS auf ± {Formatting.Number((int)Math.Ceiling(fix.AccuracyMetres))} m genau. Für den Start sind {Formatting.Number((int)StartGenauigkeit)} m nötig. Im Freien warten."
        : "Suche Standort der Wasserentnahme …";

    private string? HoehenText => _hoehen switch
    {
        Hoehenquelle.Keine when _punkte.Count > 0 && _bestand.FehlenHoehenBei(_punkte[0].Position) => $"{OhneHoehenText} {PlanenViewModel.OhneHoehenText}",
        Hoehenquelle.Keine => OhneHoehenText,
        Hoehenquelle.Barometer => BarometerText,
        _ => null,
    };

    // Before anything is recorded the pump gives all it has.
    private decimal Rest => Strecke.Plan is { Pumpen: > 0 } p
        ? Math.Max(p.Abschnitte[^1].Enddruck - p.Auftrag.Eingangsdruck, 0m)
        : Einstellungen.Auftrag.Verfuegbar;

    /// <summary>The helper is on screen again: a recording under way goes on, and so does an alarm nobody confirmed.</summary>
    public async Task BetreteAsync()
    {
        _isDa = true;
        if (Laeuft)
        {
            LaeuteWennNoetig();
            await WeiterAsync();
        }
    }

    /// <summary>The helper was left: no GPS and no alarm runs on unseen. The recording is kept and paused.</summary>
    public void Verlasse()
    {
        _isDa = false;
        Sucht = false;
        HalteAn();
        if (Laeuft)
        {
            Schreibe();
        }

        Zugang.Verwerfe();
    }

    /// <summary>
    /// System Back closes what is open. While recording it asks once more, because leaving pauses it.
    /// </summary>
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
        else if (HasWeglassfrage)
        {
            PumpeBehalten();
        }
        else if (Strecke.HasAbstandsfrage)
        {
            Strecke.SchliesseFrage();
        }
        else if (Strecke.IsVersetzen)
        {
            Strecke.Versetzt = null;
        }
        else if (Sucht)
        {
            Abbrechen();
        }
        else if (Laeuft)
        {
            var jetzt = _time.GetUtcNow();
            if (_zurueckGefragt is { } vorhin && jetzt - vorhin < ZurueckFrist)
            {
                _zurueckGefragt = null;
                return false;
            }

            _zurueckGefragt = jetzt;
            Geaendert();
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

    /// <summary>AUFZEICHNUNG STARTEN at the Wasserentnahme, or the way to the recording there is.</summary>
    [RelayCommand]
    private async Task Starten()
    {
        if (HasFahrt || Sucht)
        {
            Ansicht = Ansicht.Karte;
            return;
        }

        Sucht = true;
        Karte.Fix = null;
        _druck = null;
        _barometer?.Start();
        if (!await Zugang.StarteAsync(this))
        {
            Abbrechen();
            return;
        }

        if (Sucht)
        {
            Ansicht = Ansicht.Karte;
        }
    }

    /// <summary>Gives up waiting for the first position.</summary>
    [RelayCommand]
    private void Abbrechen()
    {
        Sucht = false;
        HalteAn();
        Ansicht = Ansicht.Einstellungen;
    }

    /// <summary>VERSTANDEN: the alarm ends; the pumps stay where they were marked.</summary>
    [RelayCommand]
    private void Verstanden()
    {
        _bestaetigt = _pumpen.Count;
        _alarm?.Stop();
        Schreibe();
        Geaendert();
    }

    private bool KannPumpeSetzen => ZeigtFahrtknoepfe && Strecke.Plan is { Pumpen: > 0 } p && p.Abschnitte[^1].Laenge > 0;

    /// <summary>PUMPE HIER SETZEN: a pump where the vehicle is now, earlier than the pressure asks for one.</summary>
    [RelayCommand(CanExecute = nameof(KannPumpeSetzen))]
    private void PumpeSetzen()
    {
        NimmAufLetzten();

        // On these last metres the pressure ran out: the pump is marked already, and the alarm says so.
        if (IsAlarm || Strecke.Plan is not { Pumpen: > 0 } plan)
        {
            return;
        }

        // The place is fixed now: the vehicle may drive on before the user answers.
        Strecke.SetzeOderFrage(plan.Abschnitte[^1].Laenge, plan.Pumpen, () => SetzePumpe(plan.Laenge));
    }

    private void SetzePumpe(int meter)
    {
        _pumpen = [.. _pumpen, meter];
        _bestaetigt = _pumpen.Count;
        Rechne();
        Schreibe();
    }

    /// <summary>WASSERABGABE SETZEN: the Wasserabgabe is where the vehicle is now.</summary>
    [RelayCommand]
    private void Beenden()
    {
        NimmAufLetzten();
        _bestaetigt = _pumpen.Count;
        Laeuft = false;
        HalteAn();
        Rechne();
        _fragtWeglassen = LetzteNoetige is not null;
        Schreibe();
        Geaendert();
    }

    /// <summary>WEGLASSEN: every pump behind the one that reaches the Behälter goes.</summary>
    [RelayCommand]
    private void PumpeWeglassen()
    {
        if (!HasWeglassfrage || LetzteNoetige is not { } n || Strecke.Plan is not { } plan)
        {
            return;
        }

        // A pump marked at the very end is not in the plan and not in the question: it stays.
        _weggelassen = [.. plan.Standorte.Skip(n)];
        _pumpen = [.. _pumpen.Except(_weggelassen)];
        _bestaetigt = _pumpen.Count;
        _fragtWeglassen = false;

        // Stored before the page says so: the crew may take the pump away at once, and the app must
        // not have forgotten that if it is killed.
        Schreibe(sofort: true);
        Rechne();
    }

    /// <summary>BEHALTEN: every pump stays where it was marked.</summary>
    [RelayCommand]
    private void PumpeBehalten()
    {
        _fragtWeglassen = false;
        Schreibe();
        Geaendert();
    }

    /// <summary>WEITER AUFZEICHNEN: BEENDEN was tapped too early. The way from there to here is a gap.</summary>
    [RelayCommand]
    private async Task Fortsetzen()
    {
        _fragtWeglassen = false;

        // The plan has no pump at its very end, but one may have been marked there.
        _pumpen = [.. (Strecke.Plan?.Standorte.Skip(1) ?? []).Union(_pumpen).Union(_weggelassen).Order()];

        // The crew has to hear of the pumps that are back: they may have been taken away.
        _bestaetigt = _weggelassen.Count > 0 ? _pumpen.IndexOf(_weggelassen[0]) : _pumpen.Count;
        _weggelassen = [];
        Strecke.Versetzt = null;
        Laeuft = true;
        Karte.Folgt = true;
        Ansicht = Ansicht.Karte;
        LaeuteWennNoetig();
        Rechne();
        Schreibe();
        await WeiterAsync();
    }

    [RelayCommand]
    private void ZeigeEinstellungen()
    {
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
    private void Loeschen() => FragtLoeschen = true;

    [RelayCommand]
    private void Behalten() => FragtLoeschen = false;

    [RelayCommand]
    private void WirklichLoeschen()
    {
        FragtLoeschen = false;
        _punkte.Clear();
        _pumpen = [];
        _bestaetigt = 0;
        _fragtWeglassen = false;
        _weggelassen = [];
        Strecke.Zeige(null, []);
        _deviceOnly.Set([new(KopfKey, string.Empty), new(PunkteKey, string.Empty), new(FrageKey, string.Empty)]);
        Karte.Fix = null;
        Ansicht = Ansicht.Einstellungen;
        Geaendert();
    }

    [RelayCommand]
    private Task HandleStatus() => Zugang.HandleCommand.ExecuteAsync(null);

    partial void OnLaeuftChanged(bool value)
    {
        Einstellungen.IsFrei = !value;
        _zurueckGefragt = null;
        OnPropertyChanged(nameof(StartLabel));
    }

    // Goes on with the recording, or with the start of one, after an interruption.
    private async Task WeiterAsync()
    {
        if (!Laeuft)
        {
            await Starten();
            return;
        }

        _letzterFix = null;
        if (_hoehen == Hoehenquelle.Barometer)
        {
            _druck = null;
            _barometer?.Start();
        }

        // Left, or ended, while Android's dialog was open: then the screen may go off.
        if (await Zugang.StarteAsync(this) && _isDa && Laeuft)
        {
            _awake?.Hold(WasserfoerderungModule.HelperId);
        }

        Geaendert();
    }

    // MEIN STANDORT, after the user looked elsewhere on the map.
    private Task FolgeWieder()
    {
        Karte.Folgt = true;
        if (Karte.Fix is { } fix)
        {
            Karte.Folge(fix.Position);
        }

        return Task.CompletedTask;
    }

    private void HalteAn()
    {
        _quelle.Beende(this);
        _barometer?.Stop();
        _alarm?.Stop();
        _awake?.Release(WasserfoerderungModule.HelperId);
        _letzterFix = null;
    }

    private void OnFix(object? sender, GeoFixEventArgs e)
    {
        if (!Sucht && !Laeuft)
        {
            return;
        }

        var fix = e.Fix;
        Karte.Fix = fix;
        if (_zurueckGefragt is { } vorhin && _time.GetUtcNow() - vorhin >= ZurueckFrist)
        {
            _zurueckGefragt = null;
        }

        if (Sucht)
        {
            Karte.GeheZu(fix.Position);

            // The vehicle may still have been driving at an earlier fix.
            if (!fix.IsEarlier && fix.AccuracyMetres <= StartGenauigkeit)
            {
                Beginne(fix);
            }
        }
        else if (fix.AccuracyMetres <= FahrtGenauigkeit && !fix.IsEarlier)
        {
            Karte.Folge(fix.Position);
            NimmAuf(fix, Math.Max(Punktabstand, fix.AccuracyMetres));
            _letzterFix = fix.Time;
        }

        Geaendert();
    }

    private void Beginne(GeoFix fix)
    {
        var ohnePaket = _druck is null ? Hoehenquelle.Keine : Hoehenquelle.Barometer;
        _hoehen = _bestand.Hoehen.HeightAt(fix.Position) is null ? ohnePaket : Hoehenquelle.Kartenpaket;
        if (_hoehen != Hoehenquelle.Barometer)
        {
            _barometer?.Stop();
        }

        _punkte.Add(new Streckenpunkt(fix.Position, HoeheBei(fix.Position)));
        _letzterFix = fix.Time;
        Sucht = false;
        Laeuft = true;
        Karte.Folgt = true;
        _awake?.Hold(WasserfoerderungModule.HelperId);
        Rechne();
        Schreibe();
    }

    // The way grows to this fix, if the phone has really moved.
    private void NimmAuf(GeoFix fix, double mindestens)
    {
        var letzter = _punkte[^1].Position;
        var metres = GeoMath.Metres(letzter, fix.Position);
        if (metres < mindestens)
        {
            return;
        }

        var luecke = metres > Lueckenlaenge && (_letzterFix is not { } zuletzt || fix.Time - zuletzt > Lueckendauer);
        if (_hoehen == Hoehenquelle.Kartenpaket)
        {
            // Two fixes of a fast vehicle, or the ends of a gap, are further apart than the terrain is even.
            _punkte.AddRange(Wasserfoerderung.Strecke.Zwischenpunkte(letzter, fix.Position).Select(p => new Streckenpunkt(p, HoeheBei(p), luecke)));
        }
        else
        {
            _punkte.Add(new Streckenpunkt(fix.Position, HoeheBei(fix.Position), luecke));
        }

        Rechne();
        if (_time.GetUtcNow() - _geschrieben >= Schreibabstand)
        {
            Schreibe();
        }
    }

    // The last metres to where the vehicle stands now count too, once the user says that this is the place.
    private void NimmAufLetzten()
    {
        if (Karte.Fix is { AccuracyMetres: <= FahrtGenauigkeit } fix && _letzterFix is not null)
        {
            NimmAuf(fix, 1);
        }
    }

    private void Rechne()
    {
        // No list but its own: the route on the map must not change under it.
        var strecke = _punkte.Count > 0 ? new Strecke([.. _punkte]) : null;
        Strecke.Zeige(strecke, _pumpen, zusatz: IsFertig && _hoehen == Hoehenquelle.Barometer ? ["Die Höhen kommen vom Barometer des Geräts."] : null, offen: Laeuft);

        // Every pump the pressure asked for is fixed where it was marked: the crew was told so, and
        // what is driven after must not move it.
        if (Laeuft && Strecke.Plan is { ZuSteilAb: null } plan && plan.Verstaerkerpumpen > _pumpen.Count)
        {
            _pumpen = [.. plan.Standorte.Skip(1)];

            // A pump the user is still asked about would stand before this one and move it.
            Strecke.SchliesseFrage();
            Schreibe();
            Geaendert();
            LaeuteWennNoetig();
        }

        Geaendert();
    }

    private void LaeuteWennNoetig()
    {
        if (IsAlarm)
        {
            _alarm?.Start();
        }
    }

    private double? HoeheBei(GeoPoint punkt) => _hoehen switch
    {
        Hoehenquelle.Kartenpaket => _bestand.Hoehen.HeightAt(punkt),
        Hoehenquelle.Barometer => _druck is { } p ? Barometerhoehe(p) : null,
        _ => null,
    };

    /// <summary>
    /// The height of an air pressure in the ICAO standard atmosphere, in metres. Only differences
    /// within one drive are used, for which the weather's own pressure cancels out.
    /// </summary>
    public static double Barometerhoehe(double hectopascal) => 44330.77 * (1 - Math.Pow(hectopascal / 1013.25, 0.190263));

    // PUMPE VERSETZEN, or other settings, on the finished recording.
    private void PumpenVersetzt()
    {
        if (IsFertig)
        {
            _pumpen = [.. Strecke.Gesetzt];
            _bestaetigt = _pumpen.Count;
            _fragtWeglassen = false;

            // They were left out of a plan that is no more. The pressure asks for new ones where needed.
            _weggelassen = [];
            Schreibe();
        }
    }

    private void Schreibe(bool sofort = false)
    {
        _geschrieben = _time.GetUtcNow();
        KeyValuePair<string, string>[] werte =
        [
            new(KopfKey, string.Join('|', Laeuft ? Laufend : Beendet, _hoehen, Ablage.Meter(_pumpen), _bestaetigt.ToString(CultureInfo.InvariantCulture))),
            new(PunkteKey, Ablage.Punkte(_punkte)),
            new(FrageKey, _fragtWeglassen || _weggelassen.Count > 0 ? string.Join('|', Herkunft, _fragtWeglassen ? Offen : string.Empty, Ablage.Meter(_weggelassen)) : string.Empty),
        ];
        if (!sofort || !_deviceOnly.TrySetNow(werte))
        {
            _deviceOnly.Set(werte);
        }
    }

    // The recording as it was kept. One that was under way goes on when the page is next on screen.
    private void Rehydrate()
    {
        var kopf = (_deviceOnly.Get(KopfKey) ?? string.Empty).Split('|');
        if (kopf.Length != 4 || !Enum.TryParse(kopf[1], out _hoehen) || Ablage.LiesPunkte(_deviceOnly.Get(PunkteKey)) is not { } punkte)
        {
            return;
        }

        _punkte.AddRange(punkte);
        _pumpen = [.. Ablage.LiesMeter(kopf[2])];
        _bestaetigt = int.TryParse(kopf[3], NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? Math.Min(n, _pumpen.Count) : _pumpen.Count;
        Laeuft = string.Equals(kopf[0], Laufend, StringComparison.Ordinal);
        var frage = (_deviceOnly.Get(FrageKey) ?? string.Empty).Split('|');
        if (frage.Length == 3 && string.Equals(frage[0], Herkunft, StringComparison.Ordinal))
        {
            _fragtWeglassen = string.Equals(frage[1], Offen, StringComparison.Ordinal);
            _weggelassen = [.. Ablage.LiesMeter(frage[2])];
        }

        Ansicht = Ansicht.Karte;
        Karte.GeheZu(punkte[^1].Position);
        Rechne();
    }

    private void Geaendert()
    {
        string[] namen =
        [
            nameof(HasFahrt), nameof(IsFertig), nameof(IsAlarm), nameof(ZeigtFahrt), nameof(ZeigtFahrtknoepfe), nameof(Weglassfrage), nameof(HasWeglassfrage), nameof(ZeigtStrecke), nameof(StartLabel),
            nameof(StatusAktion), nameof(Status), nameof(FahrtTitel), nameof(RestText), nameof(Verbraucht), nameof(VerbrauchtText),
            nameof(SeitPumpeText), nameof(GesamtText), nameof(AlarmText), nameof(AlarmAbschnitt), nameof(AlarmDruck), nameof(AlarmTitel),
        ];
        foreach (var name in namen)
        {
            OnPropertyChanged(name);
        }

        PumpeSetzenCommand.NotifyCanExecuteChanged();
    }
}
