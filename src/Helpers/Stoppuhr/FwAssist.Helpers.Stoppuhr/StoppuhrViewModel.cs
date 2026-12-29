using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;
using FwAssist.Core;

namespace FwAssist.Helpers.Stoppuhr;

/// <summary>
/// Start, stop, zurücksetzen, and the times a run is held to (#99): the Zeitansagen and Höchstzeit
/// of a Leistungsprüfung, the user's own Zeitmarken, or none. A mark reached rings the
/// <see cref="IAttentionSignal"/> and says which mark it was; past the Höchstzeit the time turns red
/// and says ZEIT ÜBERSCHRITTEN. Every check reads the clock, so a mark passed while the phone slept
/// rings once when it wakes. The chosen Vorgabe and the own times are kept in
/// <see cref="IHelperSettings"/>. So is the run itself, in the settings that stay on the device:
/// Android kills a background app without warning, and a Stoppuhr started for a Leistungsprüfung
/// has to be running still when the app comes back (#129). While it runs it keeps the screen on.
/// </summary>
public sealed partial class StoppuhrViewModel : ObservableObject, IMitAbkuerzungen
{
    public const string UeberschrittenText = "ZEIT ÜBERSCHRITTEN";

    /// <summary>What a screen reader says when the Stoppuhr starts; the running time is not read out.</summary>
    public const string GestartetText = "Stoppuhr läuft.";

    /// <summary>What a screen reader says when it stops, followed by the time it stopped at.</summary>
    public const string GestopptText = "Gestoppt bei";

    /// <summary>Shown under a time that was worked out from the phone's clock after a restart.</summary>
    public const string GeschaetztText = "Nach einem Neustart aus der Uhrzeit berechnet. Die Zeit kann abweichen.";

    /// <summary>Shown above the Vorgaben while they cannot be changed: only at 00:00 (#179).</summary>
    public const string GesperrtText = "Ändern erst nach STOPP und ZURÜCKSETZEN.";

    /// <summary>What a screen reader hears before the time that RÜCKGÄNGIG brought back.</summary>
    public const string WiederhergestelltText = "Zeit wiederhergestellt.";

    /// <summary>Shown where the tone is heard only while the app is in front, as in the web app.</summary>
    public const string TonNurVorneText = "Kein Ton, wenn das Telefon gesperrt oder lautlos ist oder die App im Hintergrund.";

    /// <summary>Where the run is kept, as <see cref="StopwatchState.Persisted"/> writes it.</summary>
    public const string LaufKey = StoppuhrModule.HelperId + ".lauf";

    /// <summary>Where it is kept that the run's time was worked out from the phone's clock: "1", or empty.</summary>
    public const string GeschaetztKey = StoppuhrModule.HelperId + ".lauf.geschaetzt";

    /// <summary>
    /// How long a run keeps the screen on. A Leistungsprüfung is over in minutes; a Stoppuhr left
    /// running must not hold the screen, and the battery, for the rest of the day.
    /// </summary>
    public static readonly TimeSpan WachBis = TimeSpan.FromMinutes(30);

    private const string VorgabeKey = StoppuhrModule.HelperId + ".vorgabe";
    private const string HoechstzeitKey = StoppuhrModule.HelperId + ".hoechstzeit";
    private const string MarkenKey = StoppuhrModule.HelperId + ".zeitmarken";

    private readonly TimeProvider _time;
    private readonly ITicker _ticker;
    private readonly IHelperSettings _settings;
    private readonly IAttentionSignal? _signal;
    private readonly IScreenReader? _screenReader;
    private readonly IHelperSettings _runSettings;
    private readonly IScreenAwake? _awake;
    private StopwatchState _state = StopwatchState.Zero;
    private IDisposable? _tick;
    private VorgabeOption _selected;
    private Zeitvorgabe _vorgabe = Zeitvorgabe.Ohne;
    private Zeitmarkenlauf _lauf = new(Zeitvorgabe.Ohne, TimeSpan.Zero);
    private StopwatchState? _vorReset;
    private bool _vorResetGeschaetzt;

    /// <inheritdoc />
    public IReadOnlyList<Abkuerzung> Abkuerzungen => StoppuhrAbkuerzungen.Alle;

    /// <summary>Whether ZURÜCKSETZEN can be taken back.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UndoResetCommand))]
    private bool _canUndoReset;

    /// <param name="time">The clock.</param>
    /// <param name="ticker">What redraws the running time.</param>
    /// <param name="settings">Where the Vorgabe and the own times are kept.</param>
    /// <param name="signal">Rings for a mark.</param>
    /// <param name="screenReader">Says a mark, a start and a stop.</param>
    /// <param name="runSettings">Where the run is kept; the settings that never leave the device, because a run restored on another phone means nothing.</param>
    /// <param name="awake">Keeps the screen on while it runs.</param>
    public StoppuhrViewModel(
        TimeProvider time,
        ITicker ticker,
        IHelperSettings? settings = null,
        IAttentionSignal? signal = null,
        IScreenReader? screenReader = null,
        IHelperSettings? runSettings = null,
        IScreenAwake? awake = null)
    {
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(ticker);
        _time = time;
        _ticker = ticker;
        _settings = settings ?? new InMemoryHelperSettings();
        _signal = signal;
        _screenReader = screenReader;
        _runSettings = runSettings ?? new InMemoryHelperSettings();
        _awake = awake;

        // Before the Vorgabe is applied below, so its marks are followed from the restored time:
        // what was passed while the app was gone does not ring.
        // A time worked out from the phone's clock stays one until ZURÜCKSETZEN, however often
        // the app comes back in between.
        _state = StopwatchState.Rehydrate(_runSettings.Get(LaufKey), Now(), _time.GetUtcNow(), out var estimated);
        _isGeschaetzt = estimated || string.Equals(_runSettings.Get(GeschaetztKey), "1", StringComparison.Ordinal);
        if (estimated)
        {
            // Anchored to this boot from here on, so the next restore is exact again.
            Persist();
        }

        _isRunning = _state.IsRunning;
        _display = Formatting.Duration(TimeSpan.Zero);
        _hoechstzeit = _settings.Get(HoechstzeitKey) ?? string.Empty;
        _marken = _settings.Get(MarkenKey) ?? string.Empty;

        // The tone says that a mark was passed, the screen which one. A screen reader says both,
        // and at once: a second later the Trupp is past it.
        screenReader.AnnounceChanges(this, nameof(Marke), () => Marke, atOnce: true);
        screenReader.AnnounceChanges(this, nameof(IsUeberschritten), () => IsUeberschritten ? UeberschrittenText : null, atOnce: true);
        screenReader.AnnounceChanges(this, nameof(HoechstzeitError), () => HoechstzeitError);
        screenReader.AnnounceChanges(this, nameof(MarkenError), () => MarkenError);

        Vorgaben =
        [
            .. Leistungspruefung.Vorgaben.Select(v => new VorgabeOption(v.Id, v.Label, v.Title, Select)),
            new VorgabeOption(EigeneZeiten.Id, "EIGENE", "Eigene Zeitmarken", Select),
            new VorgabeOption(Zeitvorgabe.Ohne.Id, Zeitvorgabe.Ohne.Label, Zeitvorgabe.Ohne.Title, Select),
        ];

        // An id no option has, from an older or damaged file, opens without marks. It is applied
        // directly, not through Select: a run that comes back with a time is locked (#179), and its
        // Vorgabe still has to apply. The lock is worked out once it has.
        var stored = _settings.Get(VorgabeKey);
        _selected = Vorgaben.FirstOrDefault(o => string.Equals(o.Id, stored, StringComparison.Ordinal)) ?? Vorgaben[^1];
        _selected.IsSelected = true;
        Apply(_selected);
        UpdateLock();
        if (IsRunning)
        {
            _tick = _ticker.Subscribe(Refresh);
        }

        Refresh();
    }

    /// <summary>Whether the page says when the tone does not sound: see <see cref="TonNurVorneText"/>.</summary>
    public bool ZeigtTonNurVorne => _signal?.OnlyInFront ?? false;

    /// <summary>The selector: the Leistungsprüfungen, then EIGENE, then OHNE.</summary>
    public IReadOnlyList<VorgabeOption> Vorgaben { get; }

    [ObservableProperty]
    private string _display;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StartStopLabel))]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    private bool _isRunning;

    public string StartStopLabel => IsRunning ? "STOPP" : "START";

    /// <summary>The last mark reached, e.g. "01:30 – Wasser am Verteiler"; empty before the first.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMarke))]
    private string _marke = string.Empty;

    public bool HasMarke => Marke.Length > 0;

    [ObservableProperty]
    private bool _isUeberschritten;

    /// <summary>The time on screen was worked out from the phone's clock: see <see cref="GeschaetztText"/>.</summary>
    [ObservableProperty]
    private bool _isGeschaetzt;

    [ObservableProperty]
    private bool _isEigene;

    /// <summary>
    /// Whether the Vorgabe and the own times may change: only at 00:00, stopped and reset. A mis-tap
    /// with gloves during a run, or before the stopped time is written down, must not change which
    /// marks the run was held to (#179).
    /// </summary>
    [ObservableProperty]
    private bool _canChangeVorgabe;

    private string _hoechstzeit;

    private string _marken;

    /// <summary>The own Höchstzeit as typed, m:ss; empty for none. Kept as it is while <see cref="CanChangeVorgabe"/> is false.</summary>
    public string Hoechstzeit
    {
        get
        {
            return _hoechstzeit;
        }

        set
        {
            if (!CanChangeVorgabe)
            {
                // The field shows what it had again.
                OnPropertyChanged();
                return;
            }

            if (SetProperty(ref _hoechstzeit, value))
            {
                _settings.Set(HoechstzeitKey, value);
                ApplyVorgabe();
            }
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHoechstzeitError))]
    private string _hoechstzeitError = string.Empty;

    public bool HasHoechstzeitError => HoechstzeitError.Length > 0;

    /// <summary>The own Zeitmarken as typed, e.g. "1:30 Wasser am Verteiler, 2:00". Kept as they are while <see cref="CanChangeVorgabe"/> is false.</summary>
    public string Marken
    {
        get
        {
            return _marken;
        }

        set
        {
            if (!CanChangeVorgabe)
            {
                OnPropertyChanged();
                return;
            }

            if (SetProperty(ref _marken, value))
            {
                _settings.Set(MarkenKey, value);
                ApplyVorgabe();
            }
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMarkenError))]
    private string _markenError = string.Empty;

    public bool HasMarkenError => MarkenError.Length > 0;

    /// <summary>What the chosen Vorgabe is, in words.</summary>
    [ObservableProperty]
    private string _vorgabeTitle = string.Empty;

    /// <summary>Its times, e.g. "Höchstzeit 03:10 · Zeitmarken 60 s, 120 s, 180 s"; empty for none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVorgabeTimes))]
    private string _vorgabeTimes = string.Empty;

    public bool HasVorgabeTimes => VorgabeTimes.Length > 0;

    /// <summary>When to start the clock, for a Leistungsprüfung; empty otherwise.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLeistungspruefung))]
    private string _vorgabeStart = string.Empty;

    /// <summary>Whether a Leistungsprüfung is chosen, which shows its start, its Quelle and its exceptions.</summary>
    public bool IsLeistungspruefung => VorgabeStart.Length > 0;

    [ObservableProperty]
    private string _vorgabeSource = string.Empty;

    public static string Abweichungen => Leistungspruefung.Abweichungen;

    /// <summary>
    /// Whether <paramref name="runSettings"/> hold a run that was not stopped. The app then creates
    /// the Stoppuhr as it starts, not when its page is first opened: its marks have to ring and the
    /// screen has to stay on wherever the user lands after Android killed the process.
    /// </summary>
    public static bool IsRunKept(IHelperSettings? runSettings) =>
        runSettings?.Get(LaufKey)?.Contains(';', StringComparison.Ordinal) == true;

    [RelayCommand]
    private void StartStop()
    {
        ForgetReset();
        var now = Now();
        _state = _state.IsRunning ? _state.Stop(now) : _state.Start(now);
        IsRunning = _state.IsRunning;
        UpdateLock();
        Persist();

        // Tick only while running: a stopped stopwatch has nothing to redraw, and a ticker with no
        // subscriber stops its timer, so an idle app does not wake the phone once a second.
        if (IsRunning)
        {
            _tick ??= _ticker.Subscribe(Refresh);
        }
        else
        {
            _tick?.Dispose();
            _tick = null;
        }

        Refresh();

        // After the refresh, so the time read out is the one the display stopped at.
        _screenReader?.Announce(IsRunning ? GestartetText : $"{GestopptText} {Display}", atOnce: true);
    }

    private bool CanReset() => !IsRunning;

    [RelayCommand(CanExecute = nameof(CanReset))]
    private void Reset()
    {
        // A reset of nothing leaves an earlier offer standing.
        if (_state.ElapsedAt(Now()) > TimeSpan.Zero)
        {
            _vorReset = _state;
            _vorResetGeschaetzt = IsGeschaetzt;
            CanUndoReset = true;
        }

        _state = StopwatchState.Zero;
        _lauf = new Zeitmarkenlauf(_vorgabe, TimeSpan.Zero);
        IsGeschaetzt = false;
        UpdateLock();
        Persist();
        Refresh();
    }

    /// <summary>
    /// RÜCKGÄNGIG: the stopped time is back, until the next START. It is what gets written down
    /// after a Leistungsprüfung, and ZURÜCKSETZEN sits beside START (#129).
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanUndoReset))]
    private void UndoReset()
    {
        if (_vorReset is not { } before)
        {
            return;
        }

        _state = before;
        IsGeschaetzt = _vorResetGeschaetzt;
        ForgetReset();
        UpdateLock();

        // The marks follow from the restored time: what it had passed does not ring again.
        _lauf = new Zeitmarkenlauf(_vorgabe, _state.ElapsedAt(Now()));
        Persist();
        Refresh();
        _screenReader?.Announce($"{WiederhergestelltText} {Display}", atOnce: true);
    }

    private void ForgetReset()
    {
        _vorReset = null;
        CanUndoReset = false;
    }

    private void UpdateLock() =>
        CanChangeVorgabe = !_state.IsRunning && _state.ElapsedAt(Now()) == TimeSpan.Zero;

    private void Select(VorgabeOption option)
    {
        if (CanChangeVorgabe)
        {
            Apply(option);
        }
        else if (!ReferenceEquals(option, _selected))
        {
            // The button taken back, the chosen one checked again: one stays chosen throughout.
            option.IsSelected = false;
            _selected.IsSelected = true;
        }
    }

    private void Apply(VorgabeOption option)
    {
        _selected = option;
        foreach (var other in Vorgaben.Where(o => !ReferenceEquals(o, option)))
        {
            other.IsSelected = false;
        }

        _settings.Set(VorgabeKey, option.Id);
        IsEigene = string.Equals(option.Id, EigeneZeiten.Id, StringComparison.Ordinal);
        ApplyVorgabe();
    }

    // Builds the chosen Vorgabe and follows it from the time already run. It changes only at 00:00,
    // but RÜCKGÄNGIG may bring a time back under one chosen since: that rings for nothing behind
    // it. An own entry that does not read leaves out only that part.
    private void ApplyVorgabe()
    {
        HoechstzeitError = string.Empty;
        MarkenError = string.Empty;
        if (IsEigene)
        {
            if (!EigeneZeiten.TryParseHoechstzeit(Hoechstzeit, out var hoechstzeit))
            {
                HoechstzeitError = EigeneZeiten.HoechstzeitError;
            }

            if (!EigeneZeiten.TryParseMarken(Marken, out var marken, out var error))
            {
                MarkenError = error;
            }

            _vorgabe = EigeneZeiten.Vorgabe(hoechstzeit, marken);
        }
        else
        {
            _vorgabe = Leistungspruefung.Vorgaben.FirstOrDefault(v => string.Equals(v.Id, _selected.Id, StringComparison.Ordinal)) ?? Zeitvorgabe.Ohne;
        }

        VorgabeTitle = _selected.Name;
        VorgabeTimes = Times(_vorgabe);
        VorgabeStart = _vorgabe.Start;
        VorgabeSource = _vorgabe.Source;
        _lauf = new Zeitmarkenlauf(_vorgabe, _state.ElapsedAt(Now()));
        Refresh();
    }

    private void Refresh()
    {
        var elapsed = _state.ElapsedAt(Now());
        Display = Formatting.Duration(elapsed);
        if (_lauf.Advance(elapsed))
        {
            _signal?.Play();
        }

        Marke = _lauf.Erreicht is { } erreicht ? $"{erreicht.Zeit} – {erreicht.Text}" : string.Empty;
        IsUeberschritten = _lauf.IsUeberschritten;

        // Holding and releasing twice does nothing, so every refresh may say it again.
        if (IsRunning && elapsed < WachBis)
        {
            _awake?.Hold(StoppuhrModule.HelperId);
        }
        else
        {
            _awake?.Release(StoppuhrModule.HelperId);
        }
    }

    // Written when the run changes, never while it ticks: the clock does the counting.
    private void Persist()
    {
        _runSettings.Set(LaufKey, _state.Persisted(Now(), _time.GetUtcNow()));
        _runSettings.Set(GeschaetztKey, IsGeschaetzt ? "1" : string.Empty);
    }

    private static string Times(Zeitvorgabe vorgabe)
    {
        var parts = new List<string>(2);
        if (vorgabe.Hoechstzeit is { } hoechstzeit)
        {
            parts.Add($"Höchstzeit {Formatting.Duration(hoechstzeit)}");
        }

        if (vorgabe.Marken.Count > 0)
        {
            parts.Add($"Zeitmarken {string.Join(", ", vorgabe.Marken.Select(m => m.Zeit))}");
        }

        return string.Join(" · ", parts);
    }

    // The monotonic clock as a span since its own arbitrary zero: only differences mean anything.
    private TimeSpan Now() => _time.GetElapsedTime(0, _time.GetTimestamp());
}
