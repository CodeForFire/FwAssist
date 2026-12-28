using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.Core;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// A Schlauchstrecke and its pumps, as both tabs show them: the marks on the map, the totals, the
/// sections, what to watch out for and how it was calculated. Also PUMPE VERSETZEN, which puts a
/// pump where a vehicle can stand.
/// </summary>
public sealed partial class SchlauchstreckeViewModel : ObservableObject
{
    /// <summary>One tap moves a pump by the length of a B- or A-Schlauch.</summary>
    public const int SchrittMeter = 20;

    /// <summary>
    /// A pump closer than this to the one before it, in metres of hose, is asked about, because it is
    /// more likely a stray tap (#315). Our own choice, not a figure from a Merkblatt.
    /// </summary>
    public const int NaheMeter = 100;

    /// <summary>A fingertip, in dp: a tap this close to a pump, a Wegpunkt or the line means it.</summary>
    public const double Tippweite = 32;

    private readonly EinstellungenViewModel _einstellungen;
    private readonly KarteViewModel _karte;
    private readonly Action _geaendert;
    private readonly Func<GeoPoint, Task<bool>>? _erreichbar;
    private IReadOnlyList<Kartenmarke> _weitere = [];
    private IReadOnlyList<string> _zusatz = [];
    private IReadOnlyList<int> _unerreichbar = [];
    private int _pruefung;

    // What TROTZDEM SETZEN does, and whether it was already tapped for the pump being moved.
    private Action? _trotzdem;
    private bool _naheGewollt;

    /// <param name="einstellungen">What to calculate with; a change calculates anew.</param>
    /// <param name="karte">The map that shows the route.</param>
    /// <param name="geaendert">Called when the pumps changed, so the tab can keep them.</param>
    /// <param name="erreichbar">Whether a vehicle gets to a point; null where that is not asked.</param>
    public SchlauchstreckeViewModel(
        EinstellungenViewModel einstellungen,
        KarteViewModel karte,
        Action geaendert,
        Func<GeoPoint, Task<bool>>? erreichbar = null)
    {
        ArgumentNullException.ThrowIfNull(einstellungen);
        _einstellungen = einstellungen;
        _karte = karte;
        _geaendert = geaendert;
        _erreichbar = erreichbar;
        einstellungen.PropertyChanged += (_, e) =>
        {
            // The pumps the user moved stood where they did for another pressure.
            if (e.PropertyName == nameof(EinstellungenViewModel.Auftrag) && Strecke is not null)
            {
                Versetzt = null;
                Plane([]);
                _geaendert();
            }
        };
    }

    public Strecke? Strecke { get; private set; }

    /// <summary>Where the user put pumps, and those before them, in metres from the Wasserentnahme.</summary>
    public IReadOnlyList<int> Gesetzt { get; private set; } = [];

    /// <summary>The last check for vehicle access, for a test to await.</summary>
    public Task Pruefung { get; private set; } = Task.CompletedTask;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPlan))]
    [NotifyPropertyChangedFor(nameof(LaengeText))]
    [NotifyPropertyChangedFor(nameof(PumpenText))]
    [NotifyPropertyChangedFor(nameof(ReserveText))]
    [NotifyPropertyChangedFor(nameof(FuellenText))]
    [NotifyPropertyChangedFor(nameof(Ansage))]
    [NotifyPropertyChangedFor(nameof(Abschnitte))]
    [NotifyPropertyChangedFor(nameof(Abgabe))]
    [NotifyPropertyChangedFor(nameof(Hinweise))]
    [NotifyPropertyChangedFor(nameof(HasHinweise))]
    [NotifyPropertyChangedFor(nameof(Rechenweg))]
    [NotifyPropertyChangedFor(nameof(VersetzenText))]
    [NotifyCanExecuteChangedFor(nameof(VersetzenStartenCommand))]
    [NotifyCanExecuteChangedFor(nameof(ZurueckVersetzenCommand))]
    [NotifyCanExecuteChangedFor(nameof(VorVersetzenCommand))]
    [NotifyCanExecuteChangedFor(nameof(NaechstePumpeCommand))]
    private Pumpenplan? _plan;

    /// <summary>The number of the pump being moved; null while none is.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVersetzen))]
    [NotifyPropertyChangedFor(nameof(ZeigtVersetzen))]
    [NotifyPropertyChangedFor(nameof(VersetzenText))]
    [NotifyCanExecuteChangedFor(nameof(ZurueckVersetzenCommand))]
    [NotifyCanExecuteChangedFor(nameof(VorVersetzenCommand))]
    private int? _versetzt;

    /// <summary>"Nur 12 m Schlauch bis Pumpe 2. Pumpe wirklich hier setzen?"; null while nothing is asked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAbstandsfrage))]
    [NotifyPropertyChangedFor(nameof(ZeigtVersetzen))]
    private string? _abstandsfrage;

    public bool HasPlan => Plan is { Pumpen: > 0 };

    public bool IsVersetzen => Versetzt is not null;

    public bool HasAbstandsfrage => Abstandsfrage is not null;

    /// <summary>The buttons that move a pump; the question takes their place.</summary>
    public bool ZeigtVersetzen => IsVersetzen && !HasAbstandsfrage;

    /// <summary>"1.350 m · +132 m".</summary>
    public string LaengeText => Plan is { } p ? $"{Anzeige.Meter(p.Laenge)} · {Anzeige.Hoehe(p.Profil.Unterschied(0, p.Laenge))}" : string.Empty;

    /// <summary>"4 Verstärkerpumpen · 69 B-Schläuche".</summary>
    public string PumpenText => Plan is { } p
        ? $"{Anzeige.Verstaerkerpumpen(p.Verstaerkerpumpen)} · {Anzeige.Schlaeuche(p.Schlaeuche, p.Auftrag)}"
        : string.Empty;

    public string ReserveText
    {
        get
        {
            if (Plan is not { } p)
            {
                return string.Empty;
            }

            var pumpen = p.Reservepumpen == 1 ? "1\u00A0Pumpe" : $"{Formatting.Number(p.Reservepumpen)}\u00A0Pumpen";
            return $"Dazu die Pumpe an der Entnahme. Reserve: {pumpen}, {Anzeige.Schlaeuche(p.Reserveschlaeuche, p.Auftrag)}";
        }
    }

    public string FuellenText => Plan is { } p
        ? $"Füllen: mindestens {Formatting.Number(p.Fuellminuten)}\u00A0min · {Formatting.Number(p.Fuellmenge)}\u00A0l"
        : string.Empty;

    /// <summary>The totals for a screen reader, once they changed.</summary>
    public string? Ansage => HasPlan ? $"Schlauchstrecke {LaengeText}. {PumpenText}. {FuellenText}." : null;

    public IReadOnlyList<AbschnittZeile> Abschnitte => Plan is { } p ? [.. p.Abschnitte.Select(a => AbschnittZeile.Von(a, p))] : [];

    /// <summary>Where the list ends; null without pumps, and while the route is still being driven.</summary>
    public AbgabeZeile? Abgabe => Plan is { Pumpen: > 0 } p && Strecke is { } s && !IsOffen ? AbgabeZeile.Von(p, s) : null;

    public IReadOnlyList<string> Hinweise
    {
        get
        {
            if (Plan is not { } plan)
            {
                return [];
            }

            List<string> hinweise = [.. Foerderhinweise.Zu(plan)];
            hinweise.AddRange(_unerreichbar.Select(n => $"Pumpe {n}: Dort führt kein befahrbarer Weg hin. Pumpe versetzen."));
            hinweise.AddRange((Strecke?.Luecken ?? []).Select(l =>
                $"Bei {Anzeige.Meter((int)l.Von)} fehlt die Aufzeichnung für {Anzeige.Meter((int)Math.Ceiling(l.Bis - l.Von))} Luftlinie. Der Weg dort kann länger sein."));
            hinweise.AddRange(_zusatz);
            return hinweise;
        }
    }

    public bool HasHinweise => Hinweise.Count > 0;

    public IReadOnlyList<string> Rechenweg => Plan is { } p ? WasserfoerderungRechenweg.Zeilen(p.Auftrag, p) : [];

    public string VersetzenText => Versetzt is { } n && Plan is { } p && n <= p.Pumpen
        ? $"Pumpe {n} bei {Anzeige.Meter(p.Standorte[n - 1])}"
        : string.Empty;

    /// <summary>
    /// Shows <paramref name="strecke"/>, null for none, with the first pumps at
    /// <paramref name="gesetzt"/>. <paramref name="weitere"/> are marks beside the pumps, such as
    /// Wegpunkte, and <paramref name="zusatz"/> hints beside those of the plan. While the route
    /// still grows it is <paramref name="offen"/>.
    /// </summary>
    public void Zeige(
        Strecke? strecke,
        IReadOnlyList<int> gesetzt,
        IReadOnlyList<Kartenmarke>? weitere = null,
        IReadOnlyList<string>? zusatz = null,
        bool offen = false)
    {
        var neu = !ReferenceEquals(strecke, Strecke);
        Strecke = strecke;
        _weitere = weitere ?? [];
        _zusatz = zusatz ?? [];
        IsOffen = offen;
        Versetzt = null;
        if (neu)
        {
            _karte.Linie = strecke?.Linie ?? [];
        }

        _karte.Ausschnitt = offen || strecke is null ? [] : _karte.Linie;
        Plane(gesetzt);
    }

    /// <summary>Other marks beside the pumps; the route and the pumps stay.</summary>
    public void ZeigeWeitere(IReadOnlyList<Kartenmarke> weitere)
    {
        ArgumentNullException.ThrowIfNull(weitere);
        _weitere = weitere;
        ZeigeMarken();
    }

    /// <summary>The route is still being driven: it has no Wasserabgabe yet.</summary>
    public bool IsOffen { get; private set; }

    /// <summary>A tap while a pump is being moved: on another pump it takes that one, on the line it puts the pump there.</summary>
    public void Tippe(GeoPoint punkt)
    {
        ArgumentNullException.ThrowIfNull(punkt);
        if (HasAbstandsfrage || Versetzt is not { } nummer || Plan is not { } plan || Strecke is not { } strecke)
        {
            return;
        }

        var weite = _karte.Meter(Tippweite, punkt);
        var naechste = plan.Standorte
            .Select((meter, i) => (Nummer: i + 1, Abstand: GeoMath.Metres(strecke.Bei(meter), punkt)))
            .Skip(1)
            .MinBy(p => p.Abstand);
        if (naechste.Nummer != nummer && naechste.Abstand <= weite)
        {
            Versetzt = naechste.Nummer;
            return;
        }

        var (bei, abstand) = strecke.Lage(punkt);
        if (abstand <= weite)
        {
            Versetze(nummer, (int)bei);
        }
    }

    [RelayCommand(CanExecute = nameof(HasVerstaerkerpumpe))]
    private void VersetzenStarten() => Versetzt = 2;

    [RelayCommand]
    private void VersetzenBeenden() => Versetzt = null;

    /// <summary>The next pump along the hose, after the last one the first again.</summary>
    [RelayCommand(CanExecute = nameof(HasVerstaerkerpumpe))]
    private void NaechstePumpe() => Versetzt = Versetzt is { } n && Plan is { } p && n < p.Pumpen ? n + 1 : 2;

    /// <summary>The pump goes back towards the Wasserentnahme.</summary>
    [RelayCommand(CanExecute = nameof(KannZurueck))]
    private void ZurueckVersetzen() => Versetze(Versetzt ?? 0, Standort - SchrittMeter);

    /// <summary>The pump goes on again, as far as the pressure reaches.</summary>
    [RelayCommand(CanExecute = nameof(KannVor))]
    private void VorVersetzen() => Versetze(Versetzt ?? 0, Standort + SchrittMeter);

    /// <summary>
    /// Runs <paramref name="setze"/>, which puts a pump <paramref name="abstand"/> metres of hose
    /// after pump <paramref name="vorige"/>: at once, or when that is very close, once the user said so.
    /// </summary>
    public void SetzeOderFrage(int abstand, int vorige, Action setze)
    {
        ArgumentNullException.ThrowIfNull(setze);
        if (abstand >= NaheMeter)
        {
            setze();
            return;
        }

        _trotzdem = setze;
        Abstandsfrage = $"Nur {Anzeige.Meter(abstand)} Schlauch bis {(vorige == 1 ? "zur Pumpe an der Entnahme" : $"Pumpe {vorige}")}. Pumpe wirklich hier setzen?";
    }

    /// <summary>ABBRECHEN: the pumps stay as they are.</summary>
    [RelayCommand]
    private void NichtSetzen() => SchliesseFrage();

    [RelayCommand]
    private void TrotzdemSetzen()
    {
        var setze = _trotzdem;
        SchliesseFrage();
        setze?.Invoke();
    }

    /// <summary>Takes the question back without an answer; nothing is set.</summary>
    public void SchliesseFrage()
    {
        _trotzdem = null;
        Abstandsfrage = null;
    }

    private bool HasVerstaerkerpumpe => Plan is { Verstaerkerpumpen: > 0 };

    private int Standort => Versetzt is { } n && Plan is { } p && n <= p.Pumpen ? p.Standorte[n - 1] : 0;

    private bool KannZurueck => Versetzt is { } n && Standort > Grenzen(n).Von;

    private bool KannVor => Versetzt is { } n && Standort < Grenzen(n).Bis;

    // Between the pump before it and the last metre the pressure from there reaches.
    private (int Von, int Bis) Grenzen(int nummer)
    {
        if (Plan is not { } plan || nummer < 2 || nummer > plan.Pumpen)
        {
            return (0, 0);
        }

        var vorige = plan.Standorte[nummer - 2];
        return (vorige + 1, Math.Min(Pumpenplaner.ReichtBis(plan.Auftrag, plan.Profil, vorige), plan.Laenge - 1));
    }

    private void Versetze(int nummer, int meter)
    {
        var (von, bis) = Grenzen(nummer);
        if (Plan is not { } plan || bis < von)
        {
            return;
        }

        // Asked once for a pump on its way back, not at every step, and not while it moves away again.
        var ziel = Math.Clamp(meter, von, bis);
        if (ziel < Standort && !_naheGewollt)
        {
            var vorige = nummer - 1;
            var abstand = ziel - plan.Standorte[vorige - 1];
            SetzeOderFrage(abstand, vorige, () =>
            {
                _naheGewollt = abstand < NaheMeter;
                VersetzeNach(plan, nummer, ziel);
            });
            return;
        }

        VersetzeNach(plan, nummer, ziel);
    }

    private void VersetzeNach(Pumpenplan plan, int nummer, int meter)
    {
        Plane([.. plan.Standorte.Skip(1).Take(nummer - 2), meter]);

        // Moved on, a pump may take over from the one after it.
        if (Plan is not { } neu || nummer > neu.Pumpen)
        {
            Versetzt = null;
        }

        _geaendert();
    }

    private void Plane(IReadOnlyList<int> gesetzt)
    {
        Gesetzt = gesetzt;
        _unerreichbar = [];
        Plan = Strecke is { } strecke ? Pumpenplaner.Plane(_einstellungen.Auftrag, strecke.Profil, gesetzt, IsOffen) : null;
        ZeigeMarken();
        Pruefung = PruefeZufahrt();
    }

    partial void OnVersetztChanged(int? value)
    {
        // The question and its answer were about the pump moved until now.
        SchliesseFrage();
        _naheGewollt = false;
        ZeigeMarken();
    }

    private void ZeigeMarken()
    {
        if (Strecke is not { } strecke || Plan is not { } plan)
        {
            _karte.Marken = _weitere;
            return;
        }

        List<Kartenmarke> marken = [.. _weitere];
        marken.AddRange(strecke.Luecken.Select(l =>
            new Kartenmarke(strecke.Bei((l.Von + l.Bis) / 2), Markenart.Luecke, string.Empty, $"Lücke {Anzeige.Meter((int)Math.Ceiling(l.Bis - l.Von))}")));
        if (!IsOffen)
        {
            marken.Add(Kartenmarke.Wasserabgabe(strecke.Linie[^1], _einstellungen.Auftrag));
        }

        marken.AddRange(plan.Standorte.Skip(1).Select((meter, i) =>
            new Kartenmarke(strecke.Bei(meter), Markenart.Pumpe, Formatting.Number(i + 2), Anzeige.Meter(meter), i + 2 == Versetzt)));
        marken.Add(new Kartenmarke(strecke.Linie[0], Markenart.Entnahme, "1", "Entnahme"));

        // The chosen one lies on top: a pump often stands right at a Wegpunkt.
        _karte.Marken = [.. marken.OrderBy(m => m.IsGewaehlt)];
    }

    // Asks for each pump whether a vehicle gets there. The plan stands meanwhile; the hint follows.
    private async Task PruefeZufahrt()
    {
        var lauf = ++_pruefung;
        if (_erreichbar is null || Strecke is not { } strecke || Plan is not { } plan)
        {
            return;
        }

        List<int> unerreichbar = [];
        foreach (var abschnitt in plan.Abschnitte)
        {
            var istErreichbar = await _erreichbar(strecke.Bei(abschnitt.Von));
            if (!istErreichbar)
            {
                unerreichbar.Add(abschnitt.Nummer);
            }
        }

        if (lauf == _pruefung && unerreichbar.Count > 0)
        {
            _unerreichbar = unerreichbar;
            OnPropertyChanged(nameof(Hinweise));
            OnPropertyChanged(nameof(HasHinweise));
        }
    }
}
